using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;
using BlindProtocol.Core;
using BlindProtocol.Player;
using BlindProtocol.UI;
using Unity.Collections;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Multiplayer;
using UnityEngine;

namespace BlindProtocol.Multiplayer
{
    public sealed class MultiplayerSessionController : MonoBehaviour
    {
        private const string CommandMessage = "bp-command-v1";
        private const string SnapshotMessage = "bp-snapshot-v1";
        private const float SnapshotInterval = 0.1f;
        private readonly System.Collections.Generic.Dictionary<string, MovementBudget> movementBudgets = new();
        private readonly System.Collections.Generic.Dictionary<string, double> sprintNoiseAt = new();
        private const float MaximumAgentSpeed = 7.5f;
        public const ushort DefaultLanPort = 7777;

        private readonly Dictionary<string, TransformSnapshot> agentPoses = new(StringComparer.Ordinal);
        private readonly Dictionary<string, double> poseTimes = new(StringComparer.Ordinal);
        private readonly Dictionary<string, string> reconnectIdentities = new(StringComparer.Ordinal);
        private readonly HashSet<string> expiredCarriers = new(StringComparer.Ordinal);
        private readonly Dictionary<ulong, CommandRateLimiter> commandLimits = new();
        private uint localCorrectionRevision;
        private string reconnectKey;
        private string originalSessionHost;
        private bool hostLost;
        private PrototypeGameManager gameManager;
        private NetworkManager networkManager;
        private ISession session;
        private AuthoritativeSessionState authority;
        private uint localSequence;
        private ulong gameplayRevision;
        private float snapshotTimer;
        private bool executingAuthorityCommand;
        private string localPlayerId;
        private bool lanMode;
        private bool lanHost;
        private string lanServerAddress;
        private string[] lanServerAddresses = Array.Empty<string>();
        private ushort lanPort = DefaultLanPort;
        private double lanDisconnectDeadline;

        public static MultiplayerSessionController Instance { get; private set; }
        public bool IsOnline => (session != null || lanMode) && networkManager != null && networkManager.IsListening;
        public bool HasSession => session != null || lanMode || IsDisconnected;
        public bool IsHost => (lanMode ? lanHost && networkManager?.IsHost == true : session?.IsHost == true) && !hostLost;
        public bool IsBusy { get; private set; }
        public bool IsDisconnected { get; private set; }
        public string JoinCode => session?.Code ?? string.Empty;
        public bool IsLanMode => lanMode;
        public string LanServerAddress => lanServerAddress ?? string.Empty;
        public string[] LanServerAddresses => lanServerAddresses;
        public ushort LanPort => lanPort;
        public string LocalPlayerId => localPlayerId ?? string.Empty;
        public string Status { get; private set; } = "Offline development mode";
        public MultiplayerRole LocalRole { get; private set; } = MultiplayerRole.Agent;
        public MultiplayerAuthoritySnapshot AuthoritySnapshot { get; private set; }
        public bool CanStart => IsHost && authority?.CanStart == true;
        public bool MatchRunning => IsOnline && !hostLost && !IsDisconnected && (AuthoritySnapshot?.Phase == MultiplayerSessionPhase.Running || authority?.Phase == MultiplayerSessionPhase.Running);
        public int ConnectedPlayers => AuthoritySnapshot?.Players?.Count(player => player.Connected) ?? authority?.Players.Count(player => player.Connected) ?? 0;
        public bool LocalPlayerReady => AuthoritySnapshot?.Players?.FirstOrDefault(player => player.PlayerId == LocalPlayerId)?.Ready ?? false;
        public bool AreAgentsThroughExit => authority != null
            && authority.Players.Count(player=>player.Connected && player.Role==MultiplayerRole.Agent) >= (gameManager.Plan.RequiresTwoAgents ? 2 : 1)
            && authority.Players.Where(player=>player.Connected && player.Role==MultiplayerRole.Agent)
                .All(player=>agentPoses.TryGetValue(player.PlayerId,out TransformSnapshot pose)
                    && gameManager.IsThroughExit(pose.Position));

        public void Initialize(PrototypeGameManager manager)
        {
            if (Instance != null && Instance != this) throw new InvalidOperationException("Only one multiplayer controller is supported.");
            Instance = this;
            gameManager = manager != null ? manager : throw new ArgumentNullException(nameof(manager));
            gameObject.AddComponent<MultiplayerMenuPresenter>().Initialize(this);
        }

        private void Update()
        {
            if (lanMode && !lanHost && IsDisconnected && lanDisconnectDeadline > 0d
                && Time.unscaledTimeAsDouble >= lanDisconnectDeadline)
            {
                OnHostLost();
                return;
            }
            if (!IsOnline) return;
            if (IsHost && authority.ExpireDisconnectedLobbySlots(Time.unscaledTimeAsDouble) > 0)
                foreach (string key in reconnectIdentities.Keys.Where(key => !authority.Players.Any(player => player.PlayerId == reconnectIdentities[key])).ToArray()) reconnectIdentities.Remove(key);
            snapshotTimer += Time.unscaledDeltaTime;
            if (!IsHost)
            {
                if (!MatchRunning) return;
                if (snapshotTimer >= SnapshotInterval)
                {
                    snapshotTimer = 0f;
                    SendAgentPose();
                }
                return;
            }

            if (gameManager.EscapeComplete) authority.Complete();
            foreach(MultiplayerPlayerSlot player in authority.Players)
                if(!player.Connected && Time.unscaledTimeAsDouble>player.ReconnectDeadline && expiredCarriers.Add(player.PlayerId))
                    gameManager.ExecuteAsAgent(player.PlayerId,gameManager.BreakCarriedChemical);
            if (snapshotTimer < SnapshotInterval) return;
            snapshotTimer = 0f;
            BroadcastSnapshot();
        }

        // Creating and joining can be cancelled, and time out, so the menu is never stuck on "busy".
        private const int ConnectTimeoutSeconds = 30;
        private int operationAttempt;
        private Task abandonedOperation;
        private TaskCompletionSource<bool> cancelRequest;
        public bool CanCancel => IsBusy && cancelRequest != null;
        public void CancelOperation() => cancelRequest?.TrySetResult(true);

        public async void Host() => await RunOperation(HostAsync, true);
        public async void Join(string code) => await RunOperation(() => JoinAsync(code), true);
        public async void HostLan(ushort port = DefaultLanPort) => await RunOperation(() => HostLanAsync(port));
        public async void JoinLan(string address, ushort port = DefaultLanPort) => await RunOperation(() => JoinLanAsync(address, port));
        public async void Leave() => await RunOperation(LeaveAsync);
        public async void Reconnect() => await RunOperation(ReconnectAsync);

        public void SetReady(bool ready)
        {
            if (!IsOnline) return;
            if (IsHost)
            {
                authority.SetReady(NetworkManager.ServerClientId, ready);
                BroadcastSnapshot();
            }
            else SendCommand(new MultiplayerCommand { Type = MultiplayerCommandType.Ready, IntValue = ready ? 1 : 0 });
        }

        public async void StartMatch()
        {
            if (!CanStart || !authority.TryStart(NetworkManager.ServerClientId)) return;
            int agents = authority.Players.Count(player => player.Connected && player.Role == MultiplayerRole.Agent);
            gameManager.ConfigureMission(agents);
            // A rematch must use a newer correction revision, or clients would never be moved to spawn.
            Dictionary<string, uint> previous = agentPoses.ToDictionary(pair => pair.Key, pair => pair.Value.CorrectionRevision);
            agentPoses.Clear(); poseTimes.Clear(); movementBudgets.Clear(); sprintNoiseAt.Clear();
            foreach (var player in authority.Players.Where(player => player.Connected && player.Role == MultiplayerRole.Agent))
            {
                uint revision = previous.TryGetValue(player.PlayerId, out uint last) ? PoseCorrectionProtocol.Next(last) : 1;
                agentPoses[player.PlayerId] = new TransformSnapshot { Id=player.PlayerId, Position=gameManager.Layout.AgentSpawn, CorrectionRevision=revision };
                poseTimes[player.PlayerId] = Time.unscaledTimeAsDouble;
            }
            if (session is IHostSession hostSession)
            {
                hostSession.IsLocked = true;
                try { await hostSession.SavePropertiesAsync(); }
                catch (Exception exception) { UnityEngine.Debug.LogWarning("Match started, but session lock update failed: " + exception.Message); }
            }
            Status = "Match running — Hacker authority";
            gameManager.SetMultiplayerRole(MultiplayerRole.Hacker, true);
            BroadcastSnapshot();
        }

        public bool CanReturnToLobby => IsHost && authority != null && authority.Phase != MultiplayerSessionPhase.Lobby
            && (gameManager.EscapeComplete || gameManager.MissionFailed);

        // Authoritative rematch: the host clears the mission and brings the same squad back to the lobby.
        public async void ReturnToLobby()
        {
            if (!CanReturnToLobby || !authority.ReturnToLobby(NetworkManager.ServerClientId)) return;
            gameManager.ConfigureMission(1);
            Status = "Squad back in the lobby — code " + JoinCode;
            BroadcastSnapshot();
            if (session is IHostSession hostSession)
            {
                hostSession.IsLocked = false;
                try { await hostSession.SavePropertiesAsync(); }
                catch (Exception exception) { UnityEngine.Debug.LogWarning("Lobby reopened, but session unlock failed: " + exception.Message); }
            }
        }

        public bool TryRouteAgentCommand(MultiplayerCommandType type, string targetId = null, int value = 0)
        {
            if (!HasSession || IsHost || executingAuthorityCommand) return false;
            if (!IsOnline || !MatchRunning) return true;
            SendCommand(new MultiplayerCommand { Type = type, TargetId = targetId, IntValue = value });
            return true;
        }

        private async Task RunOperation(Func<Task> operation, bool connecting = false)
        {
            if (IsBusy) return;
            IsBusy = true;
            gameManager.RefreshInputOwnership();
            cancelRequest = connecting ? new TaskCompletionSource<bool>() : null;
            try
            {
                // A cancelled attempt may still be running inside the service; let it unwind first.
                if (connecting && abandonedOperation != null && !abandonedOperation.IsCompleted)
                {
                    Status = "Closing the previous attempt…";
                    await Task.WhenAny(abandonedOperation, Task.Delay(TimeSpan.FromSeconds(5)));
                }
                operationAttempt++;
                Task running = operation();
                if (connecting)
                {
                    Task finished = await Task.WhenAny(running, cancelRequest.Task, Task.Delay(TimeSpan.FromSeconds(ConnectTimeoutSeconds)));
                    if (finished != running)
                    {
                        operationAttempt++;
                        abandonedOperation = running;
                        _ = running.ContinueWith(task => { _ = task.Exception; }, TaskContinuationOptions.OnlyOnFaulted);
                        CleanupSession(finished == cancelRequest.Task ? "Cancelled. Create a room or join with a code."
                            : ConnectionErrorText.Describe(nameof(TimeoutException), null, false));
                        return;
                    }
                }
                await running;
            }
            catch (Exception exception)
            {
                UnityEngine.Debug.LogWarning("[Blind Protocol] Session operation failed: " + exception);
                string code = exception is SessionException sessionError ? sessionError.Error.ToString() : exception.GetType().Name;
                // LAN, leave and reconnect errors are written by this class and need no translation.
                string text = connecting ? ConnectionErrorText.Describe(code, exception.Message,
                    Application.internetReachability == NetworkReachability.NotReachable) : exception.Message;
                // A failed create or join leaves nothing half-open behind.
                if (connecting || (lanMode && !IsOnline && !IsDisconnected)) CleanupSession(text); else Status = text;
            }
            finally
            {
                cancelRequest = null;
                IsBusy = false;
                gameManager.RefreshInputOwnership();
            }
        }

        private static async Task LeaveQuietly(ISession stale)
        {
            try { await stale.LeaveAsync(); }
            catch (Exception exception) { UnityEngine.Debug.LogWarning("Could not leave an abandoned session: " + exception.GetType().Name); }
        }

        private async Task InitializeServicesAsync()
        {
            if (UnityServices.State == ServicesInitializationState.Uninitialized)
            {
                string profile = Application.isEditor ? "bp-editor" : "bp-player";
                string[] arguments = Environment.GetCommandLineArgs();
                int profileIndex = Array.IndexOf(arguments, "-bp-profile");
                if (profileIndex >= 0 && profileIndex + 1 < arguments.Length) profile = arguments[profileIndex + 1];
                InitializationOptions options = new InitializationOptions().SetProfile(profile);
                await UnityServices.InitializeAsync(options);
            }
            if (!AuthenticationService.Instance.IsAuthorized)
            {
                if (AuthenticationService.Instance.IsSignedIn) AuthenticationService.Instance.SignOut();
                await AuthenticationService.Instance.SignInAnonymouslyAsync();
            }
            localPlayerId = AuthenticationService.Instance.PlayerId;
            UnityEngine.Debug.Log("[Blind Protocol] Services initialized; player sign-in complete.");
        }

        private void CreateNetworkManager(bool hosting)
        {
            if (NetworkManager.Singleton != null) networkManager = NetworkManager.Singleton;
            else
            {
                GameObject networkObject = new("Blind Protocol Network");
                UnityTransport transport = networkObject.AddComponent<UnityTransport>();
                networkManager = networkObject.AddComponent<NetworkManager>();
                // A NetworkManager added from code has no config object yet.
                networkManager.NetworkConfig ??= new NetworkConfig();
                networkManager.NetworkConfig.NetworkTransport = transport;
                DontDestroyOnLoad(networkObject);
            }

            networkManager.NetworkConfig.ConnectionApproval = true;
            networkManager.NetworkConfig.ProtocolVersion = 3; // Snapshot adds the hack queue, sequence lock and campaign result.
            networkManager.NetworkConfig.EnableSceneManagement = false;
            networkManager.NetworkConfig.ConnectionData = Encoding.UTF8.GetBytes(localPlayerId);
            networkManager.NetworkConfig.PlayerPrefab = null;
            networkManager.ConnectionApprovalCallback = null;
            networkManager.ConnectionApprovalCallback = ApproveConnection;
            networkManager.OnClientDisconnectCallback -= OnClientDisconnected;
            networkManager.OnClientConnectedCallback -= OnClientConnected;
            networkManager.OnClientDisconnectCallback += OnClientDisconnected;
            networkManager.OnClientConnectedCallback += OnClientConnected;
        }

        private async Task HostAsync()
        {
            int attempt = operationAttempt;
            Status = "Signing in…";
            await InitializeServicesAsync();
            if (attempt != operationAttempt) return;
            authority = new AuthoritativeSessionState();
            CreateNetworkManager(true);
            SessionOptions options = new SessionOptions
            {
                Name = "Blind Protocol",
                Type = "blind-protocol-phase-4-v1",
                MaxPlayers = AuthoritativeSessionState.MaximumPlayers,
                IsPrivate = true,
                IsLocked = false
            }.WithRelayNetwork();
            Status = "Creating private session…";
            var created = await MultiplayerService.Instance.CreateSessionAsync(options);
            if (attempt != operationAttempt) { await LeaveQuietly(created); return; }
            session = created;
            ObserveSessionLifetime();
            localPlayerId = "hacker-host";
            LocalRole = MultiplayerRole.Hacker;
            RegisterMessages();
            gameManager.SetMultiplayerRole(LocalRole, true);
            AuthoritySnapshot = authority.CreateSnapshot();
            Status = "Private session ready — code " + session.Code;
            UnityEngine.Debug.Log("[Blind Protocol] Private session created; host owns simulation.");
            BroadcastSnapshot();
        }

        private async Task JoinAsync(string code)
        {
            localCorrectionRevision = 0;
            if (string.IsNullOrWhiteSpace(code)) throw new ArgumentException("Enter a session code.");
            int attempt = operationAttempt;
            Status = "Signing in…";
            await InitializeServicesAsync();
            if (attempt != operationAttempt) return;
            CreateNetworkManager(false);
            Status = "Joining private session…";
            var joined = await MultiplayerService.Instance.JoinSessionByCodeAsync(code.Trim().ToUpperInvariant(), new JoinSessionOptions { Type = "blind-protocol-phase-4-v1" });
            if (attempt != operationAttempt) { await LeaveQuietly(joined); return; }
            session = joined;
            ObserveSessionLifetime();
            LocalRole = MultiplayerRole.Agent;
            RegisterMessages();
            gameManager.SetMultiplayerRole(LocalRole, true);
            Status = "Connected as Field Agent";
            IsDisconnected = false;
        }

        private Task HostLanAsync(ushort port)
        {
            if (port == 0) throw new ArgumentOutOfRangeException(nameof(port), "LAN port must be between 1 and 65535.");
            lanServerAddresses = GetLocalIpv4Addresses();
            if (lanServerAddresses.Length == 0)
                throw new InvalidOperationException("No active private IPv4 address was found. Connect the host to the target LAN and retry.");
            lanServerAddress = lanServerAddresses[0];
            lanPort = port;
            lanMode = true;
            lanHost = true;
            localPlayerId = "hacker-host";
            LocalRole = MultiplayerRole.Hacker;
            authority = new AuthoritativeSessionState();
            CreateNetworkManager(true);
            UnityTransport transport = networkManager.GetComponent<UnityTransport>();
            transport.SetConnectionData(lanServerAddress, port, "0.0.0.0");
            if (!networkManager.StartHost())
            {
                CleanupSession("LAN host failed to start. Check the port and firewall.");
                throw new InvalidOperationException("Could not start LAN host.");
            }
            RegisterMessages();
            gameManager.SetMultiplayerRole(LocalRole, true);
            AuthoritySnapshot = authority.CreateSnapshot();
            Status = $"LAN host ready — choose an address below (UDP {port})";
            BroadcastSnapshot();
            return Task.CompletedTask;
        }

        private Task JoinLanAsync(string address, ushort port)
        {
            if (!IPAddress.TryParse(address?.Trim(), out IPAddress parsed) || parsed.AddressFamily != AddressFamily.InterNetwork || IPAddress.IsLoopback(parsed))
                throw new ArgumentException("Enter the host's local IPv4 address (for example 192.168.1.20).", nameof(address));
            if (port == 0) throw new ArgumentOutOfRangeException(nameof(port), "LAN port must be between 1 and 65535.");
            lanServerAddress = parsed.ToString();
            lanPort = port;
            lanMode = true;
            lanHost = false;
            localPlayerId = "lan-agent-" + Guid.NewGuid().ToString("N");
            LocalRole = MultiplayerRole.Agent;
            CreateNetworkManager(false);
            networkManager.GetComponent<UnityTransport>().SetConnectionData(lanServerAddress, port);
            if (!networkManager.StartClient())
            {
                CleanupSession("LAN connection could not start. Check the address and port.");
                throw new InvalidOperationException("Could not start LAN client.");
            }
            RegisterMessages();
            gameManager.SetMultiplayerRole(LocalRole, true);
            Status = $"Connecting to LAN host {lanServerAddress}:{port}…";
            IsDisconnected = false;
            return Task.CompletedTask;
        }

        private static string[] GetLocalIpv4Addresses()
        {
            List<string> interfaceAddresses = new();
            try
            {
                foreach (NetworkInterface networkInterface in NetworkInterface.GetAllNetworkInterfaces())
                {
                    if (networkInterface.OperationalStatus != OperationalStatus.Up
                        || networkInterface.NetworkInterfaceType == NetworkInterfaceType.Loopback) continue;
                    try
                    {
                        foreach (UnicastIPAddressInformation unicast in networkInterface.GetIPProperties().UnicastAddresses)
                            if (IsPrivateIpv4(unicast.Address) && !interfaceAddresses.Contains(unicast.Address.ToString()))
                                interfaceAddresses.Add(unicast.Address.ToString());
                    }
                    catch (NetworkInformationException) { }
                }
            }
            catch (NetworkInformationException) { }
            if (interfaceAddresses.Count > 0) return interfaceAddresses.ToArray();
            return Dns.GetHostAddresses(Dns.GetHostName())
                .Where(IsPrivateIpv4)
                .Select(address => address.ToString())
                .Distinct(StringComparer.Ordinal)
                .ToArray();
        }

        private static bool IsPrivateIpv4(IPAddress address)
        {
            if (address.AddressFamily != AddressFamily.InterNetwork || IPAddress.IsLoopback(address)) return false;
            byte[] bytes = address.GetAddressBytes();
            return bytes[0] == 10 || (bytes[0] == 172 && bytes[1] >= 16 && bytes[1] <= 31)
                || (bytes[0] == 192 && bytes[1] == 168);
        }

        private async Task LeaveAsync()
        {
            try { if (session != null) await session.LeaveAsync(); }
            catch (Exception exception) { UnityEngine.Debug.LogWarning("Session service leave failed; clearing the local session: " + exception.GetType().Name); }
            finally
            {
                CleanupSession("Offline short mission. Close this panel to play.");
                gameManager.ApplyRemoteAgentRepresentations(Array.Empty<TransformSnapshot>());
                gameManager.ConfigureMission(1);
                gameManager.Agent.ApplyAuthoritativeCorrection(gameManager.Layout.AgentSpawn);
            }
        }

        private async Task ReconnectAsync()
        {
            if (lanMode)
            {
                if (lanHost || string.IsNullOrEmpty(lanServerAddress) || string.IsNullOrEmpty(reconnectKey))
                    throw new InvalidOperationException("This LAN connection cannot be resumed. Leave and join the host again.");
                Status = "Reconnecting to LAN host…";
                await WaitForLanClientShutdownAsync();
                CreateNetworkManager(false);
                networkManager.NetworkConfig.ConnectionData = Encoding.UTF8.GetBytes("resume:" + reconnectKey);
                networkManager.GetComponent<UnityTransport>().SetConnectionData(lanServerAddress, lanPort);
                if (!networkManager.StartClient()) throw new InvalidOperationException("LAN reconnect could not start.");
                RegisterMessages();
                IsDisconnected = false;
                return;
            }
            if (session == null) throw new InvalidOperationException("No interrupted session is available.");
            Status = "Reconnecting…";
            networkManager.NetworkConfig.ConnectionData = Encoding.UTF8.GetBytes("resume:" + reconnectKey);
            await session.ReconnectAsync();
            RegisterMessages();
            IsDisconnected = false;
            Status = LocalRole == MultiplayerRole.Hacker ? "Reconnected as Hacker" : "Reconnected as Field Agent";
        }

        private async Task WaitForLanClientShutdownAsync()
        {
            if (networkManager == null || (!networkManager.IsListening && !networkManager.ShutdownInProgress)) return;
            TaskCompletionSource<bool> stopped = new();
            Action<bool> onClientStopped = _ => stopped.TrySetResult(true);
            networkManager.OnClientStopped += onClientStopped;
            try
            {
                if (networkManager.IsListening) networkManager.Shutdown(true);
                Task timeout = Task.Delay(TimeSpan.FromSeconds(5));
                if (await Task.WhenAny(stopped.Task, timeout) != stopped.Task)
                    throw new TimeoutException("LAN client shutdown did not finish. Leave the session and retry.");
                await Task.Yield();
            }
            finally { networkManager.OnClientStopped -= onClientStopped; }
        }

        private void CleanupSession(string status)
        {
            if(session!=null) { session.SessionHostChanged-=OnSessionHostChanged; session.Deleted-=OnHostLost; }
            session = null;
            lanMode = false;
            lanHost = false;
            lanServerAddress = null;
            lanServerAddresses = Array.Empty<string>();
            lanPort = DefaultLanPort;
            lanDisconnectDeadline = 0d;
            hostLost = false;
            authority = null;
            AuthoritySnapshot = null;
            agentPoses.Clear();
            poseTimes.Clear();
            movementBudgets.Clear();
            sprintNoiseAt.Clear();
            reconnectIdentities.Clear();
            expiredCarriers.Clear();
            commandLimits.Clear();
            localCorrectionRevision = 0;
            reconnectKey = null;
            localSequence = 0;
            DetachNetworkCallbacks();
            if (networkManager != null && networkManager.IsListening) networkManager.Shutdown();
            gameManager.SetMultiplayerRole(MultiplayerRole.Agent, false);
            Status = status;
            IsDisconnected = false;
        }

        private void ApproveConnection(NetworkManager.ConnectionApprovalRequest request, NetworkManager.ConnectionApprovalResponse response)
        {
            string playerId = Encoding.UTF8.GetString(request.Payload ?? Array.Empty<byte>());
            bool isHostConnection = request.ClientNetworkId == NetworkManager.ServerClientId;
            if (isHostConnection) playerId = "hacker-host";
            else if (playerId.StartsWith("resume:", StringComparison.Ordinal))
            {
                if (!reconnectIdentities.TryGetValue(playerId.Substring(7), out playerId))
                {
                    response.Approved = false;
                    response.Reason = "Reconnect capability is invalid.";
                    return;
                }
                if (authority == null || !authority.Players.Any(player => player.PlayerId == playerId))
                {
                    response.Approved = false;
                    response.Reason = "Reconnect slot expired. Join a new lobby.";
                    return;
                }
            }
            else playerId = "agent-" + Guid.NewGuid().ToString("N");
            string reason = "Host authority is unavailable.";
            bool approved = authority != null && authority.TryJoin(playerId, request.ClientNetworkId, isHostConnection, Time.unscaledTimeAsDouble, out _, out reason);
            response.Approved = approved;
            response.CreatePlayerObject = false;
            response.Pending = false;
            response.Reason = approved ? string.Empty : reason;
            if (approved && !isHostConnection && !reconnectIdentities.ContainsValue(playerId))
                reconnectIdentities.Add(Guid.NewGuid().ToString("N"), playerId);
        }

        private void OnClientConnected(ulong clientId)
        {
            if (!IsHost) return;
            Status = $"Session {JoinCode} — {authority.Players.Count(player => player.Connected)}/4 connected";
            BroadcastSnapshot();
        }

        private void OnClientDisconnected(ulong clientId)
        {
            commandLimits.Remove(clientId);
            if (IsHost)
            {
                authority?.Disconnect(clientId, Time.unscaledTimeAsDouble);
                BroadcastSnapshot();
                return;
            }
            IsDisconnected = true;
            if (lanMode) lanDisconnectDeadline = Time.unscaledTimeAsDouble + 60d;
            Status = "Connection interrupted — reconnect within 60 seconds";
            gameManager.RefreshInputOwnership();
        }

        private void RegisterMessages()
        {
            if (networkManager?.CustomMessagingManager == null) return;
            networkManager.CustomMessagingManager.UnregisterNamedMessageHandler(CommandMessage);
            networkManager.CustomMessagingManager.UnregisterNamedMessageHandler(SnapshotMessage);
            if (IsHost) networkManager.CustomMessagingManager.RegisterNamedMessageHandler(CommandMessage, ReceiveCommand);
            else networkManager.CustomMessagingManager.RegisterNamedMessageHandler(SnapshotMessage, ReceiveSnapshot);
        }

        private void SendCommand(MultiplayerCommand command)
        {
            if (!IsOnline || IsHost) return;
            command.Sequence = ++localSequence;
            SendJson(CommandMessage, NetworkManager.ServerClientId, command);
        }

        private void ReceiveCommand(ulong sender, FastBufferReader reader)
        {
            if (!commandLimits.TryGetValue(sender, out CommandRateLimiter limit)) commandLimits[sender] = limit = new CommandRateLimiter();
            if (!limit.TryConsume(Time.unscaledTimeAsDouble)) return;
            if (reader.Length > 4096) return;
            MultiplayerCommand command;
            try { reader.ReadValueSafe(out string json); command = JsonUtility.FromJson<MultiplayerCommand>(json); }
            catch (Exception) { return; }
            if (command == null) return;
            if (command.Type == MultiplayerCommandType.Ready)
            {
                if (authority.ValidateCommand(sender, command.Sequence, command.Type) == CommandRejection.None
                    && authority.SetReady(sender, command.IntValue != 0)) BroadcastSnapshot();
                return;
            }

            if (command.Type == MultiplayerCommandType.AgentPose)
            {
                if (authority.ValidateCommand(sender, command.Sequence, command.Type) != CommandRejection.None) return;
                AcceptAgentPose(sender, command);
                return;
            }

            if (authority.ValidateCommand(sender, command.Sequence, command.Type, command.TargetId) != CommandRejection.None) return;
            if (!ValidateInteraction(sender, command)) return;

            ExecuteGameplayCommand(command, sender);
            gameplayRevision++;
            BroadcastSnapshot();
        }

        private void ExecuteGameplayCommand(MultiplayerCommand command, ulong sender)
        {
            executingAuthorityCommand = true;
            try
            {
                authority.TryGetPlayer(sender, out MultiplayerPlayerSlot player);
                gameManager.ExecuteAsAgent(player.PlayerId, () => { switch (command.Type)
                {
                    case MultiplayerCommandType.RequestHack: gameManager.RequestHack(gameManager.Computers.Find(item => item.Id == command.TargetId), player.PlayerId); break;
                    case MultiplayerCommandType.ToggleDoor: gameManager.ToggleDoorFromAgent(gameManager.Doors.Find(item => item.Id == command.TargetId)); break;
                    case MultiplayerCommandType.StartChemical: gameManager.StartChemical(gameManager.Stations.Find(item => item.Id == command.TargetId)); break;
                    case MultiplayerCommandType.SubmitChemical: gameManager.SubmitChemicalInput(gameManager.Stations.Find(item => item.Id == command.TargetId), (ChemicalReagent)command.IntValue); break;
                    case MultiplayerCommandType.PickUpChemical: gameManager.PickUpChemical(gameManager.Stations.Find(item => item.Id == command.TargetId)); break;
                    case MultiplayerCommandType.DeliverChemical: gameManager.DeliverChemical(); break;
                    case MultiplayerCommandType.BreakChemical: gameManager.BreakCarriedChemical(); break;
                    case MultiplayerCommandType.ActivateConsole: gameManager.ActivateConsole(command.TargetId == "console-left", player.PlayerId); break;
                    case MultiplayerCommandType.CompleteEscape: gameManager.TryCompleteEscape(); break;
                } });
            }
            finally { executingAuthorityCommand = false; }
        }

        private void SendAgentPose()
        {
            AgentController agent = gameManager.Agent;
            SendCommand(new MultiplayerCommand
            {
                Type = MultiplayerCommandType.AgentPose,
                CorrectionRevision = localCorrectionRevision,
                Position = agent.transform.position,
                Yaw = agent.transform.eulerAngles.y,
                IntValue = (agent.GetComponentInChildren<AgentFlashlight>().IsOn ? 1 : 0) | (agent.IsCrouching ? 2 : 0) | (agent.IsSprinting ? 4 : 0)
            });
        }

        private void AcceptAgentPose(ulong sender, MultiplayerCommand command)
        {
            if (!authority.TryGetPlayer(sender, out MultiplayerPlayerSlot player)) return;
            if (!agentPoses.TryGetValue(player.PlayerId, out TransformSnapshot accepted)) return;
            if (command.CorrectionRevision != accepted.CorrectionRevision) return;
            double now = Time.unscaledTimeAsDouble;
            if (float.IsNaN(command.Position.sqrMagnitude) || float.IsInfinity(command.Position.sqrMagnitude)
                || float.IsNaN(command.Yaw) || float.IsInfinity(command.Yaw) || Mathf.Abs(command.Yaw) > 360f || command.IntValue < 0 || command.IntValue > 7)
            { CorrectRejectedPose(player.PlayerId); return; }
            LaboratoryLayout layout = gameManager.Layout;
            if (command.Position.x < layout.Minimum.x || command.Position.x > layout.Maximum.x
                || command.Position.z < layout.Minimum.y || command.Position.z > layout.Maximum.y || command.Position.y < -.5f || command.Position.y > 4f)
            { CorrectRejectedPose(player.PlayerId); return; }
            if (!agentPoses.ContainsKey(player.PlayerId) && Vector3.Distance(layout.AgentSpawn, command.Position) > 4f) return;
            float travelled = 0f;
            if (agentPoses.TryGetValue(player.PlayerId, out TransformSnapshot previous))
            {
                if (!movementBudgets.TryGetValue(player.PlayerId, out MovementBudget budget)) movementBudgets[player.PlayerId] = budget = new MovementBudget();
                travelled = Vector3.Distance(previous.Position, command.Position);
                if (!budget.TryMove(travelled, now, MaximumAgentSpeed)) { CorrectRejectedPose(player.PlayerId); return; }
                Vector3 from = previous.Position + Vector3.up * .9f;
                Vector3 delta = command.Position - previous.Position;
                if (delta.sqrMagnitude > .01f && Physics.SphereCast(from, .25f, delta.normalized, out _, delta.magnitude, ~0, QueryTriggerInteraction.Ignore))
                { CorrectRejectedPose(player.PlayerId); return; }
            }
            if ((command.IntValue & 4) != 0 && gameManager.GetCarriedChemical(player.PlayerId) != null)
                gameManager.ExecuteAsAgent(player.PlayerId, gameManager.BreakCarriedChemical);
            // Offline sprinting is audible; the host raises the same noise for remote Agents.
            if ((command.IntValue & 4) != 0 && travelled > .1f && (!sprintNoiseAt.TryGetValue(player.PlayerId, out double nextNoise) || now >= nextNoise))
            {
                sprintNoiseAt[player.PlayerId] = now + .75;
                gameManager.ReportNoise(command.Position, .65f);
            }
            agentPoses[player.PlayerId] = new TransformSnapshot { Id = player.PlayerId, Position = command.Position, Yaw = command.Yaw,
                CorrectionRevision = accepted.CorrectionRevision,
                Flashlight = (command.IntValue & 1) != 0, Crouching = (command.IntValue & 2) != 0 };
            poseTimes[player.PlayerId] = now;
        }

        private void CorrectRejectedPose(string id)
        {
            if (!agentPoses.TryGetValue(id, out TransformSnapshot pose)) return;
            pose.CorrectionRevision = PoseCorrectionProtocol.Next(pose.CorrectionRevision);
            poseTimes[id] = Time.unscaledTimeAsDouble;
            movementBudgets.Remove(id);
            BroadcastSnapshot();
        }

        public bool CaptureAgent(string id)
        {
            if (!IsHost || !MatchRunning || !agentPoses.TryGetValue(id, out TransformSnapshot pose)) return false;
            gameManager.ExecuteAsAgent(id, gameManager.BreakCarriedChemical);
            gameManager.ReportIncident(AlertIncidentType.SecurityFailure, 2);
            pose.Position = gameManager.Layout.AgentSpawn;
            pose.Crouching = false;
            CorrectRejectedPose(id);
            return true;
        }

        private void BroadcastSnapshot()
        {
            if (!IsOnline || !IsHost) return;
            AuthoritySnapshot = authority.CreateSnapshot();
            TransformSnapshot[] connectedAgents = agentPoses.Values.Where(pose => authority.Players.Any(player => player.PlayerId == pose.Id && player.Connected)).ToArray();
            GameplaySnapshot snapshot = gameManager.CaptureGameplaySnapshot(++gameplayRevision, AuthoritySnapshot, connectedAgents);
            gameManager.ApplyRemoteAgentRepresentations(snapshot.Agents);
            foreach (ulong clientId in networkManager.ConnectedClientsIds)
            {
                if (clientId == NetworkManager.ServerClientId || !authority.TryGetPlayer(clientId, out MultiplayerPlayerSlot slot)) continue;
                snapshot.LocalAgentId = slot.PlayerId;
                snapshot.ReconnectKey = reconnectIdentities.FirstOrDefault(pair => pair.Value == slot.PlayerId).Key;
                snapshot.CarryingId = gameManager.GetCarriedChemical(slot.PlayerId);
                snapshot.CarryingChemical = snapshot.CarryingId != null;
                SendJson(SnapshotMessage, clientId, snapshot);
            }
        }

        private void ReceiveSnapshot(ulong sender, FastBufferReader reader)
        {
            if (sender != NetworkManager.ServerClientId) return;
            GameplaySnapshot snapshot;
            try { reader.ReadValueSafe(out string json); snapshot = JsonUtility.FromJson<GameplaySnapshot>(json); }
            catch (Exception) { return; }
            if (snapshot?.Authority == null || (AuthoritySnapshot != null && snapshot.Authority.Revision < AuthoritySnapshot.Revision)) return;
            localPlayerId = snapshot.LocalAgentId;
            reconnectKey = snapshot.ReconnectKey;
            lanDisconnectDeadline = 0d;
            AuthoritySnapshot = snapshot.Authority;
            gameManager.ApplyGameplaySnapshot(snapshot);
            TransformSnapshot local = snapshot.Agents?.FirstOrDefault(pose => pose.Id == localPlayerId);
            if (local != null && PoseCorrectionProtocol.NeedsApply(local.CorrectionRevision, localCorrectionRevision))
            {
                gameManager.Agent.ApplyAuthoritativeCorrection(local.Position);
                localCorrectionRevision = local.CorrectionRevision;
            }
            gameManager.RefreshInputOwnership();
            Status = snapshot.Authority.Phase switch
            {
                MultiplayerSessionPhase.Lobby => "Connected — set Ready",
                MultiplayerSessionPhase.Running => "Match running — Field Agent",
                MultiplayerSessionPhase.Completed => "Mission complete",
                MultiplayerSessionPhase.HostLost => "Host lost — match ended",
                _ => Status
            };
        }

        private void SendJson<T>(string messageName, ulong clientId, T value)
        {
            string json = JsonUtility.ToJson(value);
            int capacity = json.Length * sizeof(char) + 64;
            using FastBufferWriter writer = new FastBufferWriter(capacity, Allocator.Temp);
            writer.WriteValueSafe(json);
            networkManager.CustomMessagingManager.SendNamedMessage(messageName, clientId, writer, NetworkDelivery.ReliableFragmentedSequenced);
        }

        private bool ValidateInteraction(ulong sender, MultiplayerCommand command)
        {
            if (!authority.TryGetPlayer(sender, out MultiplayerPlayerSlot slot) || slot.Role != MultiplayerRole.Agent
                || !agentPoses.TryGetValue(slot.PlayerId, out TransformSnapshot pose)) return false;
            if (command.Type == MultiplayerCommandType.BreakChemical) return true;
            Vector3 target;
            if (command.Type is MultiplayerCommandType.DeliverChemical or MultiplayerCommandType.CompleteEscape) target = gameManager.ExtractionPosition;
            else
            {
                LaboratoryItemDefinition item = gameManager.Layout.Items.FirstOrDefault(value => value.Id == command.TargetId);
                if (item == null) return false;
                target = item.Position;
            }
            if (command.Type == MultiplayerCommandType.SubmitChemical && !Enum.IsDefined(typeof(ChemicalReagent), command.IntValue)) return false;
            if (command.Type == MultiplayerCommandType.ActivateConsole && command.TargetId != "console-left" && command.TargetId != "console-right") return false;
            if (Vector3.Distance(pose.Position + Vector3.up, target) > 4f) return false;
            if (!Physics.Linecast(pose.Position + Vector3.up * 1.5f, target, out RaycastHit hit, ~0, QueryTriggerInteraction.Ignore)) return true;
            string targetId = command.Type is MultiplayerCommandType.DeliverChemical or MultiplayerCommandType.CompleteEscape ? "extraction" : command.TargetId;
            return hit.collider.GetComponent<PrototypeInteractable>()?.Id == targetId;
        }

        private void DetachNetworkCallbacks()
        {
            if (networkManager == null) return;
            networkManager.OnClientDisconnectCallback -= OnClientDisconnected;
            networkManager.OnClientConnectedCallback -= OnClientConnected;
            networkManager.ConnectionApprovalCallback = null;
        }

        private void ObserveSessionLifetime()
        {
            originalSessionHost=session.Host;
            hostLost=false;
            session.SessionHostChanged+=OnSessionHostChanged;
            session.Deleted+=OnHostLost;
        }

        private void OnSessionHostChanged(string host)
        {
            if(host!=originalSessionHost)OnHostLost();
        }

        private void OnHostLost()
        {
            hostLost=true;
            IsDisconnected=false;
            Status="Hacker host lost. Match ended; leave and create a new session.";
            if(AuthoritySnapshot!=null)AuthoritySnapshot.Phase=MultiplayerSessionPhase.HostLost;
            gameManager.RefreshInputOwnership();
        }

        private void OnDestroy()
        {
            if(session!=null) { session.SessionHostChanged-=OnSessionHostChanged; session.Deleted-=OnHostLost; }
            DetachNetworkCallbacks();
            if (networkManager != null && networkManager.IsListening) networkManager.Shutdown();
            if (Instance == this) Instance = null;
        }
    }
}

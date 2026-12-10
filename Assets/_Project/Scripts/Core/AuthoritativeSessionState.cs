using System;
using System.Collections.Generic;
using System.Linq;
using BlindProtocol.Core;

namespace BlindProtocol.Multiplayer
{
    public enum MultiplayerRole { Hacker, Agent }
    public enum MultiplayerSessionPhase { Lobby, Running, Completed, HostLost }
    public enum MultiplayerCommandType
    {
        Ready,
        StartMatch,
        AgentPose,
        ToggleDoor,
        RequestHack,
        StartChemical,
        SubmitChemical,
        PickUpChemical,
        DeliverChemical,
        BreakChemical,
        ActivateConsole,
        CompleteEscape,
        ControlDoor,
        PrioritizeHack,
        CancelHack,
        SelectHack,
        ConfirmChemical
    }

    public enum CommandRejection
    {
        None,
        UnknownConnection,
        WrongRole,
        DuplicateOrStale,
        MatchNotRunning,
        InvalidTarget,
        SessionClosed
    }

    [Serializable]
    public sealed class MultiplayerPlayerSnapshot
    {
        public string PlayerId;
        public ulong ConnectionId;
        public MultiplayerRole Role;
        public int AgentNumber;
        public bool Connected;
        public bool Ready;
    }

    [Serializable]
    public sealed class MultiplayerAuthoritySnapshot
    {
        public ulong Revision;
        public MultiplayerSessionPhase Phase;
        public MultiplayerPlayerSnapshot[] Players;
    }

    public sealed class MultiplayerPlayerSlot
    {
        public string PlayerId { get; }
        public ulong ConnectionId { get; internal set; }
        public MultiplayerRole Role { get; }
        public int AgentNumber { get; }
        public bool Connected { get; internal set; }
        public bool Ready { get; internal set; }
        public double ReconnectDeadline { get; internal set; }
        public uint LastSequence { get; internal set; }

        internal MultiplayerPlayerSlot(string playerId, ulong connectionId, MultiplayerRole role, int agentNumber)
        {
            PlayerId = playerId;
            ConnectionId = connectionId;
            Role = role;
            AgentNumber = agentNumber;
            Connected = true;
        }
    }

    public sealed class AuthoritativeSessionState
    {
        public const int MaximumPlayers = 4;
        public const double ReconnectGraceSeconds = 60d;

        private readonly Dictionary<string, MultiplayerPlayerSlot> playersById = new(StringComparer.Ordinal);
        private readonly Dictionary<ulong, MultiplayerPlayerSlot> playersByConnection = new();
        private readonly TwoManSwitchState twoManSwitch = new(8f);
        private string hostPlayerId;

        public MultiplayerSessionPhase Phase { get; private set; } = MultiplayerSessionPhase.Lobby;
        public ulong Revision { get; private set; }
        public IReadOnlyCollection<MultiplayerPlayerSlot> Players => playersById.Values;
        public bool SwitchComplete => twoManSwitch.IsComplete;

        public bool TryJoin(string playerId, ulong connectionId, bool isHost, double now, out MultiplayerPlayerSlot slot, out string reason)
        {
            slot = null;
            reason = string.Empty;
            if (playersByConnection.ContainsKey(connectionId)) { reason = "Connection is already assigned."; return false; }
            if (string.IsNullOrWhiteSpace(playerId))
            {
                reason = "Authenticated player ID is required.";
                return false;
            }

            if (playersById.TryGetValue(playerId, out slot))
            {
                if (slot.Connected || now > slot.ReconnectDeadline || Phase is MultiplayerSessionPhase.Completed or MultiplayerSessionPhase.HostLost)
                {
                    reason = "Reconnect window expired or identity is already connected.";
                    return false;
                }

                playersByConnection.Remove(slot.ConnectionId);
                slot.ConnectionId = connectionId;
                slot.Connected = true;
                slot.ReconnectDeadline = 0d;
                playersByConnection[connectionId] = slot;
                Revision++;
                return true;
            }

            if (Phase != MultiplayerSessionPhase.Lobby)
            {
                reason = "Late joining is disabled after the match starts.";
                return false;
            }

            ExpireDisconnectedLobbySlots(now);
            if (playersById.Count >= MaximumPlayers || playersByConnection.ContainsKey(connectionId))
            {
                reason = "Session is full or connection is already assigned.";
                return false;
            }

            if (playersById.Count == 0 && !isHost)
            {
                reason = "The Hacker host must join first.";
                return false;
            }

            MultiplayerRole role = isHost ? MultiplayerRole.Hacker : MultiplayerRole.Agent;
            if (isHost && hostPlayerId != null)
            {
                reason = "The session already has a Hacker host.";
                return false;
            }

            int agentNumber = role == MultiplayerRole.Agent ? Enumerable.Range(1, 3).First(number => !playersById.Values.Any(item => item.AgentNumber == number)) : 0;
            slot = new MultiplayerPlayerSlot(playerId, connectionId, role, agentNumber);
            playersById.Add(playerId, slot);
            playersByConnection.Add(connectionId, slot);
            if (isHost) hostPlayerId = playerId;
            Revision++;
            return true;
        }

        public void Disconnect(ulong connectionId, double now)
        {
            if (!playersByConnection.Remove(connectionId, out MultiplayerPlayerSlot slot)) return;
            slot.Connected = false;
            slot.Ready = false;
            slot.ReconnectDeadline = now + ReconnectGraceSeconds;
            Revision++;
            if (slot.PlayerId == hostPlayerId) Phase = MultiplayerSessionPhase.HostLost;
        }

        public int ExpireDisconnectedLobbySlots(double now)
        {
            if (Phase != MultiplayerSessionPhase.Lobby) return 0;
            string[] expired = playersById.Values.Where(player => player.Role == MultiplayerRole.Agent && !player.Connected && now > player.ReconnectDeadline)
                .Select(player => player.PlayerId).ToArray();
            foreach (string id in expired) playersById.Remove(id);
            if (expired.Length > 0) Revision++;
            return expired.Length;
        }

        public bool SetReady(ulong connectionId, bool ready)
        {
            if (Phase != MultiplayerSessionPhase.Lobby || !playersByConnection.TryGetValue(connectionId, out MultiplayerPlayerSlot slot)) return false;
            slot.Ready = ready;
            Revision++;
            return true;
        }

        public bool CanStart => Phase == MultiplayerSessionPhase.Lobby
            && playersById.Values.Count(player => player.Connected && player.Role == MultiplayerRole.Agent) >= 1
            && playersById.Values.Where(player => player.Connected).All(player => player.Ready);

        public bool TryStart(ulong connectionId)
        {
            if (!CanStart || !TryGetPlayer(connectionId, out MultiplayerPlayerSlot player) || player.Role != MultiplayerRole.Hacker) return false;
            Phase = MultiplayerSessionPhase.Running;
            Revision++;
            return true;
        }

        public void Complete()
        {
            if (Phase != MultiplayerSessionPhase.Running) return;
            Phase = MultiplayerSessionPhase.Completed;
            Revision++;
        }

        // Rematch after a finished or failed mission. Only the Hacker host may call it; everyone readies up again.
        public bool ReturnToLobby(ulong connectionId)
        {
            if (Phase is not (MultiplayerSessionPhase.Running or MultiplayerSessionPhase.Completed)) return false;
            if (!TryGetPlayer(connectionId, out MultiplayerPlayerSlot host) || host.Role != MultiplayerRole.Hacker) return false;
            Phase = MultiplayerSessionPhase.Lobby;
            foreach (MultiplayerPlayerSlot slot in playersById.Values) slot.Ready = false;
            Revision++;
            return true;
        }

        public CommandRejection ValidateCommand(ulong connectionId, uint sequence, MultiplayerCommandType command, string targetId = null)
        {
            if (!Enum.IsDefined(typeof(MultiplayerCommandType), command)) return CommandRejection.InvalidTarget;
            if (!playersByConnection.TryGetValue(connectionId, out MultiplayerPlayerSlot player)) return CommandRejection.UnknownConnection;
            if (Phase is MultiplayerSessionPhase.Completed or MultiplayerSessionPhase.HostLost) return CommandRejection.SessionClosed;
            if (sequence <= player.LastSequence) return CommandRejection.DuplicateOrStale;

            MultiplayerRole requiredRole = command is MultiplayerCommandType.ControlDoor or MultiplayerCommandType.PrioritizeHack
                or MultiplayerCommandType.CancelHack or MultiplayerCommandType.SelectHack or MultiplayerCommandType.ConfirmChemical
                or MultiplayerCommandType.StartMatch ? MultiplayerRole.Hacker : MultiplayerRole.Agent;
            if (command != MultiplayerCommandType.Ready && player.Role != requiredRole) return CommandRejection.WrongRole;
            if (command is not MultiplayerCommandType.Ready and not MultiplayerCommandType.StartMatch && Phase != MultiplayerSessionPhase.Running)
                return CommandRejection.MatchNotRunning;
            if (command is not MultiplayerCommandType.Ready and not MultiplayerCommandType.StartMatch
                and not MultiplayerCommandType.AgentPose and not MultiplayerCommandType.DeliverChemical
                and not MultiplayerCommandType.CompleteEscape and not MultiplayerCommandType.BreakChemical && string.IsNullOrWhiteSpace(targetId))
                return CommandRejection.InvalidTarget;

            player.LastSequence = sequence;
            return CommandRejection.None;
        }

        public bool TryActivateConsole(ulong connectionId, uint sequence, string consoleId, double now, out CommandRejection rejection)
        {
            if (consoleId != "console-left" && consoleId != "console-right") { rejection = CommandRejection.InvalidTarget; return false; }
            rejection = ValidateCommand(connectionId, sequence, MultiplayerCommandType.ActivateConsole, consoleId);
            if (rejection != CommandRejection.None) return false;
            MultiplayerPlayerSlot player = playersByConnection[connectionId];
            bool activated = twoManSwitch.Activate(consoleId, player.PlayerId, now);
            if (activated) Revision++;
            return activated;
        }

        public bool TryGetPlayer(ulong connectionId, out MultiplayerPlayerSlot player) => playersByConnection.TryGetValue(connectionId, out player);

        public MultiplayerAuthoritySnapshot CreateSnapshot()
        {
            return new MultiplayerAuthoritySnapshot
            {
                Revision = Revision,
                Phase = Phase,
                Players = playersById.Values.OrderBy(player => player.Role).ThenBy(player => player.AgentNumber).Select(player => new MultiplayerPlayerSnapshot
                {
                    PlayerId = player.PlayerId,
                    ConnectionId = player.ConnectionId,
                    Role = player.Role,
                    AgentNumber = player.AgentNumber,
                    Connected = player.Connected,
                    Ready = player.Ready
                }).ToArray()
            };
        }
    }
}

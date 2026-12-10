using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using BlindProtocol.Core;
using BlindProtocol.Multiplayer;
using BlindProtocol.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace BlindProtocol.Tests
{
    // Opt-in screenshots of the main screens for a person to look at. It asserts nothing about looks.
    // Run: -runTests -testPlatform PlayMode -testFilter BlindProtocol.Tests.VisualReviewCapture
    // with the BP_CAPTURE_DIR environment variable set to an output folder. Needs a graphics device.
    public sealed class VisualReviewCapture
    {
        private string folder;
        private PrototypeGameManager manager;

        [UnityTest, Explicit("Visual review only")]
        public IEnumerator CaptureScreens()
        {
            folder = Environment.GetEnvironmentVariable("BP_CAPTURE_DIR");
            if (string.IsNullOrEmpty(folder)) Assert.Ignore("BP_CAPTURE_DIR is not set.");
            Directory.CreateDirectory(folder);

            yield return UnityEngine.SceneManagement.SceneManager.LoadSceneAsync("SampleScene");
            M1LabBootstrap.SuppressMainMenu = true;
            M1LabBootstrap.EnsureBuilt();
            manager = Object.FindAnyObjectByType<PrototypeGameManager>();
            manager.ConfigureMission(1);
            yield return null;

            MainMenuPresenter menu = new GameObject("Main Menu").AddComponent<MainMenuPresenter>();
            menu.Initialize(Object.FindAnyObjectByType<MultiplayerSessionController>(), manager);
            yield return Capture("01-main-menu", 1920, 1080);
            menu.SendMessage("OpenHelp");
            yield return Capture("02-how-to-play", 1280, 720);
            menu.SendMessage("BackToRoot");
            menu.SendMessage("OpenOnline");
            yield return Capture("03-play-online", 1920, 1080);
            menu.SendMessage("BackToRoot");
            MultiplayerMenuPresenter lobby = Object.FindAnyObjectByType<MultiplayerMenuPresenter>();
            if (lobby != null)
            {
                menu.SendMessage("ShowLobby");
                yield return Capture("03b-session-panel", 1280, 720);
                lobby.Show(false);
                menu.ShowMenu();
            }
            menu.SendMessage("PlayOffline");
            PauseMenuPresenter pause = new GameObject("Pause Menu").AddComponent<PauseMenuPresenter>();
            pause.Initialize(manager, Object.FindAnyObjectByType<MultiplayerSessionController>());
            pause.SendMessage("SetOpen", true);
            yield return Capture("03c-pause", 1280, 720);
            pause.SendMessage("SetOpen", false);

            yield return Capture("04-field-view", 1920, 1080);
            TutorialOverlay tutorial = Object.FindAnyObjectByType<TutorialOverlay>();
            tutorial.Begin();
            yield return Capture("05-tutorial", 1280, 720);
            tutorial.Stop();

            PrototypeComputer alpha = manager.Computers.Find(item => item.Id == "pc-alpha");
            manager.RequestHack(alpha);
            manager.ToggleHackerView();
            manager.BeginHackPuzzle(alpha);
            yield return Capture("06-hacker-sequence-lock", 1920, 1080);
            yield return Capture("07-hacker-sequence-lock-small", 960, 540);
            manager.CancelHackPuzzle();
            yield return Capture("08-hacker-queue", 1280, 720);
            manager.ToggleHackerView();

            Phase5SettingsOverlay settings = Object.FindAnyObjectByType<Phase5SettingsOverlay>();
            settings.OpenMenu();
            settings.SetDisplay(1 - settings.DisplayMode);
            yield return Capture("09-settings-display-confirm", 1280, 720);
            settings.RevertDisplayMode();
            settings.SendMessage("SetOpen", false);

            Vector3 door = manager.ExitDoor.transform.position;
            Face(new Vector3(door.x - 1.5f, 0f, door.z + 4.5f), 162f);
            yield return Capture("10-exit-locked", 1920, 1080);

            SolveAll();
            yield return Capture("11-exit-open", 1920, 1080);

            Face(manager.ExitPosition, 0f);
            yield return Capture("12-victory", 1920, 1080);
            yield return Capture("13-victory-small", 960, 540);

            Localization.SetLanguage(GameLanguage.Spanish);
            manager.RestartShortMission();
            yield return Capture("20-es-field", 1280, 720);
            menu.ShowMenu();
            yield return Capture("21-es-menu", 1280, 720);
            menu.SendMessage("PlayOffline");
            settings.OpenMenu();
            yield return Capture("22-es-settings", 1280, 720);
            settings.SendMessage("SetOpen", false);
            manager.AddAlert(100f);
            yield return Capture("23-es-countdown-field", 1280, 720);
            manager.ToggleHackerView();
            yield return Capture("24-es-countdown-hacker", 1280, 720);
            manager.ToggleHackerView();
            Time.timeScale = 100f;
            yield return new WaitForSecondsRealtime(1.6f);
            Time.timeScale = 1f;
            yield return Capture("25-es-failure", 1280, 720);
            Localization.SetLanguage(GameLanguage.English);

            manager.RestartShortMission();
            BlindProtocol.Player.AgentFlashlight torch = manager.Agent.GetComponentInChildren<BlindProtocol.Player.AgentFlashlight>();
            yield return new WaitForSecondsRealtime(1f);
            Face(manager.Layout.AgentSpawn, 0f);
            torch.SetState(true);
            yield return Capture("30-dark-light-on", 1920, 1080);
            torch.SetState(false);
            yield return Capture("31-dark-light-off", 1920, 1080);
            torch.SetState(true);

            PrototypeGuard model = manager.Guards[0];
            foreach (PrototypeGuard guard in manager.Guards) guard.enabled = false;
            model.Locomotion.Agent.enabled = false;
            Vector3 stage = manager.Layout.AgentSpawn;
            foreach ((string shot, float speed) in new[] { ("32-guard-standing", 0f), ("33-guard-walking", 2.1f), ("34-guard-running", 3.8f) })
            {
                // Seen side on from 3.5 m, gliding past at the given speed.
                Face(stage, 0f);
                model.transform.SetPositionAndRotation(stage + new Vector3(-speed * .5f, 1f, 3.5f), Quaternion.Euler(0f, 90f, 0f));
                float until = Time.time + .5f;
                while (Time.time < until)
                {
                    model.transform.position += Vector3.right * (speed * Time.deltaTime);
                    yield return null;
                }
                yield return Capture(shot, 1280, 720, () => model.transform.position += Vector3.right * (speed * Time.deltaTime));
            }
            manager.ToggleHackerView();
            yield return Capture("35-hacker-camera-dark", 1280, 720);
            manager.ToggleHackerView();
            model.transform.position = new Vector3(0f, 1f, 60f);
            for (int index = 0; index < manager.Layout.Rooms.Count; index++)
            {
                Vector3 centre = manager.Layout.Rooms[index].Center;
                Face(centre + new Vector3(1.5f, .05f, -8.5f), -48f);
                yield return Capture($"4{index}-room-west", 1280, 720);
                Face(centre + new Vector3(-1.5f, .05f, 8.5f), 132f);
                yield return Capture($"5{index}-room-east", 1280, 720);
            }
        }

        private void Face(Vector3 position, float yaw)
        {
            CharacterController body = manager.Agent.GetComponent<CharacterController>();
            body.enabled = false;
            manager.Agent.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            body.enabled = true;
            Physics.SyncTransforms();
        }

        private void SolveAll()
        {
            foreach (PrototypeComputer computer in manager.Computers)
            {
                if (!manager.IsRequiredComputer(computer.Id)) continue;
                if (manager.GetQueuePosition(computer.Id) == 0) manager.RequestHack(computer);
                manager.SelectHack(computer);
                manager.CompleteActiveHack();
            }
            PrototypeChemicalStation station = manager.Stations.Find(item => item.Id == "chemical-a");
            manager.StartChemical(station);
            manager.ToggleHackerView();
            manager.ConfirmChemical(station);
            List<ChemicalReagent> recipe = new(manager.GetRecipeForHacker(station));
            manager.ToggleHackerView();
            foreach (ChemicalReagent reagent in recipe) manager.SubmitChemicalInput(station, reagent);
            manager.PickUpChemical(station);
            manager.DeliverChemical();
        }

        private IEnumerator Capture(string name, int width, int height, Action everyFrame = null)
        {
            Camera camera = manager.Agent.GetComponentInChildren<Camera>(true);
            RenderTexture target = new(width, height, 24);
            camera.targetTexture = target;
            List<Canvas> switched = new();
            foreach (Canvas canvas in Object.FindObjectsByType<Canvas>())
            {
                if (!canvas.isRootCanvas || canvas.renderMode != RenderMode.ScreenSpaceOverlay) continue;
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = camera;
                canvas.planeDistance = camera.nearClipPlane + .01f;
                switched.Add(canvas);
            }

            // Long enough for the HUD's ten-per-second refresh and the layout rebuild.
            float ready = Time.realtimeSinceStartup + .4f;
            while (Time.realtimeSinceStartup < ready) { everyFrame?.Invoke(); yield return null; }
            Canvas.ForceUpdateCanvases();
            RenderPipeline.StandardRequest request = new() { destination = target };
            RenderPipeline.SubmitRenderRequest(camera, request);

            RenderTexture previous = RenderTexture.active;
            RenderTexture.active = target;
            Texture2D image = new(width, height, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            image.Apply();
            RenderTexture.active = previous;
            File.WriteAllBytes(Path.Combine(folder, name + ".png"), image.EncodeToPNG());

            foreach (Canvas canvas in switched)
                if (canvas != null) canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            camera.targetTexture = null;
            Object.Destroy(image);
            target.Release();
        }
    }
}

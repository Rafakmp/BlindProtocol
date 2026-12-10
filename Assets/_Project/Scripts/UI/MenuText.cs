using System;
using BlindProtocol.Player;

namespace BlindProtocol.UI
{
    // Shared player text. Controls come from the live GameplayInput bindings, not from old documents.
    public static class MenuText
    {
        public static string HowToPlay()
        {
            string Key(GameplayControl control) => GameplayInput.Label(control);
            return "TEAM\n"
                + "The host is the Hacker. Joining players are Field Agents.\n"
                + "Two players in total: short mission. Three or four: full mission with the biometric switch.\n"
                + "The Hacker sees the tactical map, cameras and door controls. Field Agents move inside the lab.\n\n"
                + "FIELD AGENT CONTROLS\n"
                + $"Move  {Key(GameplayControl.Forward)} {Key(GameplayControl.Left)} {Key(GameplayControl.Backward)} {Key(GameplayControl.Right)}\n"
                + $"Sprint  {Key(GameplayControl.Sprint)}    Crouch  {Key(GameplayControl.Crouch)} or {Key(GameplayControl.AlternateCrouch)}\n"
                + $"Interact  {Key(GameplayControl.Interact)}    Flashlight  {Key(GameplayControl.Flashlight)}\n"
                + $"Reagents  {Key(GameplayControl.Alpha)} {Key(GameplayControl.Beta)} {Key(GameplayControl.Gamma)}\n"
                + $"Break or drop container  {Key(GameplayControl.DropContainer)}\n\n"
                + "MISSION\n"
                + "1. Field Agents request Intake and Archive terminal work. The Hacker approves the hack queue.\n"
                + "2. Start the Analysis chemistry station and enter the reagent sequence from the Hacker.\n"
                + "3. Carry the container to Dispatch without breaking it, then extract.\n"
                + "Crouching and a switched-off flashlight make you harder to see. Guards hear running and broken containers.\n"
                + "A loud alert ends in a lockdown; complete the objectives and reach extraction.\n\n"
                + "MENU KEYS\n"
                + "Escape pause    F1 mission briefing    F8 session panel    F10 settings    F9 closes settings";
        }

        public static string PauseHelp()
        {
            string Key(GameplayControl control) => GameplayInput.Label(control);
            return "FIELD AGENT\n"
                + $"Move  {Key(GameplayControl.Forward)} {Key(GameplayControl.Left)} {Key(GameplayControl.Backward)} {Key(GameplayControl.Right)}\n"
                + $"Sprint  {Key(GameplayControl.Sprint)}    Crouch  {Key(GameplayControl.Crouch)} or {Key(GameplayControl.AlternateCrouch)}\n"
                + $"Interact  {Key(GameplayControl.Interact)}    Flashlight  {Key(GameplayControl.Flashlight)}\n"
                + $"Reagents  {Key(GameplayControl.Alpha)} {Key(GameplayControl.Beta)} {Key(GameplayControl.Gamma)}\n"
                + $"Break or drop container  {Key(GameplayControl.DropContainer)}\n\n"
                + "HACKER\n"
                + "Use the terminal, camera and door controls on screen. Approve the hack queue and guide the Agents.\n\n"
                + "ONLINE PAUSE\n"
                + "The pause menu is local. The mission does not stop for other players.";
        }
    }
}

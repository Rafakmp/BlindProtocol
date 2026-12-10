using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;

namespace BlindProtocol.UI
{
    public enum GameLanguage { English, Spanish }

    // One translator for every screen. Game code keeps English strings; they are translated only when drawn.
    public static class Localization
    {
        public const string PreferenceKey = "bp.settings.language";
        public static GameLanguage Language { get; private set; }
        public static event Action Changed;

        public static void Load() =>
            Language = PlayerPrefs.GetInt(PreferenceKey, 0) == 1 ? GameLanguage.Spanish : GameLanguage.English;

        public static void SetLanguage(GameLanguage language)
        {
            if (language == Language) return;
            Language = language;
            PlayerPrefs.SetInt(PreferenceKey, (int)language);
            PlayerPrefs.Save();
            Changed?.Invoke();
        }

        public static string Translate(string english) =>
            Language == GameLanguage.Spanish ? ToSpanish(english) : english;

        private static readonly Dictionary<string, string> Exact = new(StringComparer.OrdinalIgnoreCase);
        private static readonly List<(Regex pattern, string format)> Patterns = new();
        private static readonly Dictionary<string, string> Cache = new(StringComparer.Ordinal);
        // Separators that join independent pieces of one line.
        private static readonly Regex Separator = new(@"(\s+//\s+|\s+\|\s+|\s+—\s+|\s{3,})");

        public static string ToSpanish(string english)
        {
            if (string.IsNullOrEmpty(english)) return english;
            if (Cache.TryGetValue(english, out string cached)) return cached;
            if (Exact.Count == 0) Build();
            string[] lines = english.Split('\n');
            for (int index = 0; index < lines.Length; index++) lines[index] = Piece(lines[index], 0);
            string result = string.Join("\n", lines);
            if (Cache.Count > 2000) Cache.Clear();
            Cache[english] = result;
            return result;
        }

        private static string Piece(string text, int depth)
        {
            string key = text.Trim();
            if (key.Length == 0 || depth > 3) return text;
            if (Exact.TryGetValue(key, out string found)) return text.Replace(key, MatchCase(key, found));
            string[] parts = Separator.Split(key);
            if (parts.Length > 1)
            {
                for (int index = 0; index < parts.Length; index += 2) parts[index] = Piece(parts[index], depth + 1);
                return text.Replace(key, string.Concat(parts));
            }
            foreach ((Regex pattern, string format) in Patterns)
            {
                Match match = pattern.Match(key);
                if (!match.Success) continue;
                object[] values = new object[match.Groups.Count - 1];
                for (int index = 0; index < values.Length; index++) values[index] = Piece(match.Groups[index + 1].Value, depth + 1);
                return text.Replace(key, MatchCase(key, string.Format(format, values)));
            }
            return text;
        }

        private static string MatchCase(string source, string translation)
        {
            foreach (char character in source) if (char.IsLower(character)) return translation;
            return translation.ToUpperInvariant();
        }

        private static void Build()
        {
            foreach (string row in Table.Split('\n'))
            {
                int split = row.IndexOf('|');
                if (split <= 0) continue;
                string english = row.Substring(0, split).Trim();
                string spanish = row.Substring(split + 1).Trim();
                if (english.Contains("*"))
                    Patterns.Add((new Regex("^" + Regex.Escape(english).Replace("\\*", "(.+?)") + "$"), spanish));
                else Exact[english] = spanish;
            }
        }

        // english|spanish. A * captures live values; captures are translated and inserted as {0}, {1}…
        private const string Table = @"
Asymmetric cooperative stealth // one Hacker, one to three Field Agents|Sigilo cooperativo asimétrico // un Hacker y de uno a tres Agentes de campo
PLAY ONLINE|Jugar en línea
HOW TO PLAY|Cómo jugar
TUTORIAL (2-3 MINUTES)|Tutorial (2-3 minutos)
TUTORIAL|Tutorial
SETTINGS|Ajustes
PLAY OFFLINE (SHORT MISSION)|Jugar sin conexión (misión corta)
EXIT GAME|Salir del juego
Online play uses a private Relay room. The host is the Hacker.|El juego en línea usa una sala privada Relay. El anfitrión es el Hacker.
Play Online|Jugar en línea
Host as the Hacker and share the room code. Joining players are Field Agents.|Crea la sala como Hacker y comparte el código. Quienes se unan serán Agentes de campo.
CREATE ROOM (HOST AS HACKER)|Crear sala (como Hacker)
ROOM CODE|Código de sala
JOIN WITH CODE|Unirse con código
Offline development mode|Modo sin conexión
BACK|Atrás
CANCEL|Cancelar
How To Play|Cómo jugar
COOPERATIVE SESSION|Sesión cooperativa
COPY ROOM CODE|Copiar código
Room code copied to the clipboard.|Código de sala copiado.
START MATCH|Empezar partida
RECONNECT|Reconectar
LEAVE SESSION|Salir de la sesión
CLOSE [F8]|Cerrar [F8]
READY|Listo
CANCEL READY|Ya no estoy listo
NOT READY|No listo
ONLINE|En línea
OFFLINE|Desconectado
HACKER|Hacker
FIELD AGENT|Agente de campo
FIELD AGENT *|Agente de campo {0}
Waiting for players…|Esperando jugadores…
FULL MISSION — 3 terminals, 3 reagents, biometric switch|Misión completa — 3 terminales, 3 reactivos, interruptor biométrico
SHORT MISSION — 2 terminals, 1 reagent, extraction|Misión corta — 2 terminales, 1 reactivo, extracción
FULL MISSION|Misión completa
SHORT MISSION|Misión corta
3 terminals, 3 reagents, biometric switch|3 terminales, 3 reactivos, interruptor biométrico
2 terminals, 1 reagent, extraction|2 terminales, 1 reactivo, extracción
MISSION SIZE|Tamaño de la misión
chosen from the player count at start|según el número de jugadores al empezar
PLAYERS *|Jugadores {0}
All players are ready. Start the match.|Todos están listos. Empieza la partida.
START NEEDS: a Field Agent connected, and everyone (you too) READY.|Para empezar: un Agente conectado y todos (tú también) en LISTO.
Press READY, then wait for the Hacker to start the match.|Pulsa LISTO y espera a que el Hacker empiece.
PAUSED|En pausa
RESUME (ESC)|Continuar (Esc)
CONTROLS|Controles
Paused locally. Other players continue the mission.|Pausa local. Los demás siguen jugando.
Mission paused.|Misión en pausa.
ACCESSIBILITY AND SETTINGS|Accesibilidad y ajustes
MISSION PAUSED|Misión en pausa
ONLINE MISSION CONTINUES|La misión en línea continúa
F10 close|F10 cierra
KEEP THIS DISPLAY|Conservar esta pantalla
Display: fullscreen|Pantalla: completa
Display: Windowed small (1280x720)|Pantalla: ventana pequeña (1280x720)
keep it? Reverting in *|¿conservar? Se revierte en {0}
Sensitivity -|Sensibilidad -
Sensitivity +|Sensibilidad +
Sensitivity: *|Sensibilidad: {0}
Invert Y|Invertir eje Y
Invert Y: *|Invertir Y: {0}
Audio volume -|Volumen -
Audio volume +|Volumen +
Audio: *|Audio: {0}
Text size|Tamaño del texto
Text: *|Texto: {0}
High contrast markers|Marcadores de alto contraste
Contrast: *|Contraste: {0}
Subtitles / event captions|Subtítulos y avisos
Captions: *|Avisos: {0}
ON|Sí
OFF|No
HIGH|Alto
STANDARD|Normal
Next mission difficulty|Dificultad de la próxima misión
Current difficulty: *|Dificultad actual: {0}
Next mission: * (new start only)|Próxima misión: {0} (al empezar de nuevo)
Settings shared on this computer. Scroll for controls.|Ajustes guardados en este equipo. Desplázate para ver los controles.
START NEW OFFLINE MISSION (resets progress)|Nueva misión sin conexión (borra el progreso)
GAMEPLAY KEYS // keyboard and mouse|Teclas de juego // teclado y ratón
RESET GAMEPLAY KEYS|Restablecer teclas
RESUME [F10]|Continuar [F10]
Timed out. Existing binding kept.|Tiempo agotado. Se mantiene la tecla.
Cancelled. Existing binding kept.|Cancelado. Se mantiene la tecla.
FIELD TRAINING|Entrenamiento de campo
TRAINING COMPLETE|Entrenamiento completado
RESTART TUTORIAL|Reiniciar tutorial
SKIP TUTORIAL|Saltar tutorial
STEP * OF *|Paso {0} de {1}
ABOUT 3 MINUTES|Unos 3 minutos
SKIP OR RESTART ANY TIME|Salta o reinicia cuando quieras
MISSION DONE|Misión hecha
Tutorial closed. F1 opens the briefing.|Tutorial cerrado. F1 abre las instrucciones.
All training steps are complete. F9 restarts the short mission. F1 opens the briefing.|Entrenamiento terminado. F9 reinicia la misión corta. F1 abre las instrucciones.
REQUEST THE INTAKE HACK|Pide el hackeo de Admisión
Walk to the Intake terminal and press *. Press Tab to open the Hacker tools.|Ve a la terminal de Admisión y pulsa {0}. Pulsa Tab para abrir las herramientas del Hacker.
INTAKE IS PROCESSING|Procesando Admisión
*. Wait for it to finish, then press Tab.|{0}. Espera a que termine y pulsa Tab.
PROCESS THE INTAKE HACK|Procesa el hackeo de Admisión
Press Tab for Hacker view, press START on Intake, then enter the 3-symbol code with keys 1-4.|Pulsa Tab, pulsa INICIAR en Admisión e introduce el código de 3 símbolos con las teclas 1-4.
ARCHIVE IS PROCESSING|Procesando Archivo
*. Wait for completion.|{0}. Espera a que termine.
PROCESS THE ARCHIVE HACK|Procesa el hackeo de Archivo
Press Tab for Hacker view. Press START on Archive and solve its sequence lock.|Pulsa Tab, pulsa INICIAR en Archivo y resuelve su cerradura.
REQUEST THE ARCHIVE HACK|Pide el hackeo de Archivo
Walk to Archive and press *. Process it in Hacker view.|Ve a Archivo y pulsa {0}. Procésalo en la vista Hacker.
ENTER THE REAGENT SEQUENCE|Introduce la secuencia de reactivos
Hacker recipe: *|Receta del Hacker: {0}
AUTHORIZE ANALYSIS|Autoriza Análisis
Press Tab for Hacker view. Press AUTHORIZE on Analysis.|Pulsa Tab y pulsa AUTORIZAR en Análisis.
PICK UP THE CONTAINER|Recoge el contenedor
Press * at Analysis.|Pulsa {0} en Análisis.
REQUEST SYNTHESIS AT ANALYSIS|Pide la síntesis en Análisis
Press * at the Analysis station.|Pulsa {0} en la estación de Análisis.
DELIVER THE CONTAINER|Entrega el contenedor
Walk to Dispatch. Sprinting, impacts and * break it.|Camina hasta Despacho. Correr, los golpes y {0} lo rompen.
Pick it up at Analysis, walk to Dispatch and press *.|Recógelo en Análisis, camina hasta Despacho y pulsa {0}.
EXTRACT|Extracción
Red Alert is active. Walk through the open exit airlock beside the Dispatch pad.|Alerta roja activa. Cruza la esclusa de salida junto a la plataforma de Despacho.
Finish both hacks and the delivery first.|Primero termina los dos hackeos y la entrega.
REQUEST THE THREE TERMINAL HACKS|Pide los tres hackeos
Press * at each terminal. The Hacker starts each one by solving a 3-symbol sequence lock.|Pulsa {0} en cada terminal. El Hacker inicia cada una resolviendo un código de 3 símbolos.
SYNTHESIZE THE REAGENTS|Sintetiza los reactivos
Request each station as the Field Agent. Authorize and read the recipe in Hacker view.|Pide cada estación como Agente. Autoriza y lee la receta en la vista Hacker.
TWO-AGENT SWITCH|Interruptor de dos Agentes
Two distinct Field Agents activate the containment consoles within * seconds.|Dos Agentes distintos activan las consolas de contención en {0} segundos.
DELIVER EVERY CONTAINER TO DISPATCH|Entrega todos los contenedores en Despacho
Walk. Sprinting and impacts break the cargo.|Camina. Correr y los golpes rompen la carga.
When every objective is complete, all Field Agents walk through the Dispatch exit airlock.|Con todos los objetivos hechos, todos los Agentes cruzan la esclusa de salida.
MISSION FAILED|Misión fallida
F9: RESTART SHORT MISSION|F9: reiniciar misión corta
RETURN TO MAIN MENU|Volver al menú principal
RETURN SQUAD TO LOBBY|Volver a la sala con el equipo
WAITING FOR THE HOST|Esperando al anfitrión
The operation is lost. Online, only the host can return the squad to the lobby.|Operación perdida. En línea, solo el anfitrión puede volver a la sala.
The mission can no longer be completed.|Ya no es posible completar la misión.
Red alert countdown expired before extraction.|La cuenta atrás de alerta roja terminó antes de la extracción.
* Restart with F9 or return to the menu.|{0} Reinicia con F9 o vuelve al menú.
PROTOCOL COMPLETE|Protocolo completado
Every campaign objective is secured and the team is out of the facility.|Todos los objetivos están asegurados y el equipo ha salido de la instalación.
REPLAY CAMPAIGN|Repetir campaña
REPLAY CAMPAIGN (SQUAD TO LOBBY)|Repetir campaña (volver a la sala)
WAITING FOR THE HOST TO REPLAY|Esperando a que el anfitrión repita
CAMPAIGN MISSIONS|Misiones de campaña
MISSION TIME|Tiempo de misión
TERMINALS HACKED|Terminales hackeadas
REAGENTS DELIVERED|Reactivos entregados
CONTAINERS BROKEN|Contenedores rotos
FIELD AGENT // TACTICAL FEED|Agente de campo // vista táctica
MISSION OBJECTIVES|Objetivos de la misión
TERMINAL HACKS|Hackeos
TERMINAL HACKS *|Hackeos {0}
SYNTHESIS|Síntesis
SYNTHESIS *|Síntesis {0}
EXTRACTION|Extracción
EXTRACTION *|Extracción {0}
ESCAPE|Escape
ESCAPE *|Escape {0}
COMPLETE|Completada
FAILED|Fallida
LOCKED|Bloqueada
*s LEFT|quedan {0}s
QUIET|En calma
SUSPICIOUS|Sospecha
ACTIVE SEARCH|Búsqueda activa
RED ALERT|Alerta roja
ALERT *|Alerta {0}
RED ALERT   *|Alerta roja   {0}
[ALARM] SECURITY LOCKDOWN|[ALARMA] Bloqueo de seguridad
ESCAPE ACTIVE|Escape activo
GET TO DISPATCH AND WALK THROUGH THE EXIT AIRLOCK|Ve a Despacho y cruza la esclusa de salida
FINISH THE OBJECTIVES BEFORE THE COUNTDOWN ENDS|Termina los objetivos antes de que acabe la cuenta atrás
LIGHT ON|Linterna encendida
LIGHT OFF|Linterna apagada
FRAGILE CARGO|Carga frágil
WALK. Sprint or * destroys it.|Camina. Correr o {0} la destruye.
F1 BRIEFING|F1 instrucciones
TAB HACKER TOOLS|Tab herramientas Hacker
F8 SESSION|F8 sesión
F10 SETTINGS|F10 ajustes
FIELD BRIEFING // LIVE KEY MAP|Instrucciones // teclas actuales
Press F1 to open the briefing.|Pulsa F1 para abrir las instrucciones.
TAB: FIELD AGENT|Tab: Agente de campo
TAB: BACK TO THE FIELD AGENT|Tab: volver al Agente
TAB: OPEN HACKER TOOLS|Tab: abrir herramientas Hacker
F9: RESTART|F9: reiniciar
FACILITY MAP // LIVE TRACKING|Mapa de la instalación // en directo
CAMERA FEED|Cámara
< CAMERA|< Cámara
CAMERA >|Cámara >
SECURITY STATUS|Estado de seguridad
REMOTE DOORS|Puertas remotas
HACK QUEUE|Cola de hackeo
CHEMISTRY AUTHORIZATION|Autorización de química
GUARD ROSTER|Guardias
TOP|Subir
SIM A2: CONSOLE A|Sim. A2: consola A
SIM A2: CONSOLE B|Sim. A2: consola B
ENTER THE CODE FROM LEFT TO RIGHT // CLICK OR PRESS 1-4|Introduce el código de izquierda a derecha // clic o teclas 1-4
ABORT // KEEP THE REQUEST QUEUED|Abortar // la petición sigue en cola
SEQUENCE LOCK|Código de seguridad
STEP */*|Paso {0}/{1}
MISTAKES *|Errores {0}
LEGEND // LIVE SYMBOLS|Leyenda // símbolos
AGENT // friendly|Agente // aliado
GUARD // patrol|Guardia // patrulla
GUARD // suspicious or search|Guardia // sospecha o búsqueda
GUARD // pursuit|Guardia // persecución
TERMINAL // waiting|Terminal // en espera
TERMINAL // queued or processing|Terminal // en cola o procesando
TERMINAL // hacked|Terminal // hackeada
CHEMISTRY // container|Química // contenedor
CAMERA // door|Cámara // puerta
DELIVERY PAD // EXIT AIRLOCK|Zona de entrega // esclusa de salida
BLIND PROTOCOL // HACKER WORKSTATION|Blind Protocol // puesto del Hacker
BLIND PROTOCOL // EXTRACTION IN PROGRESS|Blind Protocol // extracción en curso
BLIND PROTOCOL // OPERATION COMPLETE|Blind Protocol // operación completada
OFFLINE DUAL ROLE|Sin conexión, dos roles
ONLINE SQUAD|Equipo en línea
CANCEL *|Cancelar {0}
START *|Iniciar {0}
QUEUED *|En cola {0}
RISK *|Riesgo {0}
SOLVING LOCK|Resolviendo código
AUTHORIZE *|Autorizar {0}
OPEN *|Abrir {0}
Close *|Cerrar {0}
NOT REQUIRED|No necesario
HACKED|Hackeada
WAITING FOR FIELD AGENT|Esperando al Agente
AGENT ENTERING REAGENTS|El Agente introduce reactivos
READY TO CARRY|Listo para llevar
IN TRANSIT|En transporte
DELIVERED|Entregado
REQUEST SYNTHESIS AS AGENT|Pide la síntesis como Agente
FULL MISSION ONLY|Solo misión completa
MISSION COMPLETE // OPERATION CLOSED|Misión completada // operación cerrada
NEXT: WALK TO DISPATCH AND PRESS * TO DELIVER|Siguiente: ve a Despacho y pulsa {0} para entregar
NEXT: ENTER THE REAGENTS AT *|Siguiente: introduce los reactivos en {0}
NEXT: [*] PICK UP THE CONTAINER AT *|Siguiente: [{0}] recoge el contenedor en {1}
NEXT: TAB > HACKER VIEW > AUTHORIZE *|Siguiente: Tab > vista Hacker > autorizar {0}
NEXT: [*] REQUEST SYNTHESIS AT *|Siguiente: [{0}] pide la síntesis en {1}
NEXT: TWO-AGENT SWITCH UNLOCKS *|Siguiente: el interruptor de dos Agentes desbloquea {0}
NEXT: TAB > HACKER VIEW > START * AND SOLVE THE LOCK|Siguiente: Tab > vista Hacker > iniciar {0} y resolver el código
NEXT: THE HACKER STARTS *|Siguiente: el Hacker inicia {0}
NEXT: [*] REQUEST THE HACK AT *|Siguiente: [{0}] pide el hackeo en {1}
NEXT: WALK THROUGH THE EXIT AIRLOCK IN DISPATCH|Siguiente: cruza la esclusa de salida en Despacho
[*] REQUEST HACK|[{0}] Pedir hackeo
REQUEST PENDING|Petición pendiente
QUEUE *|Cola {0}
HACKER WORKING *|Hacker trabajando {0}
OBJECTIVE COMPLETE|Objetivo cumplido
NOT REQUIRED IN THIS MISSION|No necesario en esta misión
[*] REQUEST SYNTHESIS|[{0}] Pedir síntesis
[*] CARRY CONTAINER|[{0}] Llevar contenedor
[*] DELIVER CONTAINER|[{0}] Entregar contenedor
[*] ACTIVATE|[{0}] Activar
SPECIAL REAGENT NEEDS THE TWO-AGENT SWITCH|El reactivo especial necesita el interruptor de dos Agentes
CONTAINER IN TRANSIT|Contenedor en transporte
WALK IT TO DISPATCH|Llévalo andando a Despacho
AUTHORIZED|Autorizado
* OF * REAGENTS|{0} de {1} reactivos
ENTER *|Introduce {0}
REQUEST SENT|Petición enviada
[TAB] HACKER VIEW: AUTHORIZE|[Tab] vista Hacker: autorizar
HACKER IS SOLVING THE SEQUENCE LOCK|El Hacker está resolviendo el código
EXTRACTION COMPLETE|Extracción completada
OBJECTIVES COMPLETE|Objetivos cumplidos
LEAVE THROUGH THE EXIT AIRLOCK|Sal por la esclusa de salida
DELIVER CONTAINERS HERE|Entrega aquí los contenedores
EXIT AIRLOCK LOCKED|Esclusa de salida bloqueada
EXIT|Salida
OPEN|Abierta
WALK THROUGH TO EXTRACT|Crúzala para extraer
FINISH ALL OBJECTIVES|Termina todos los objetivos
BIOMETRIC CONSOLE|Consola biométrica
CLICK TO RESUME CONTROL|Haz clic para recuperar el control
Request the Intake terminal. Coordinate with the Hacker. F1: mission briefing.|Pide la terminal de Admisión. Coordínate con el Hacker. F1: instrucciones.
SHORT MISSION: Intake and Archive terminals, Analysis reagent, then extract at Dispatch. No biometric switch.|Misión corta: terminales de Admisión y Archivo, reactivo de Análisis y extracción en Despacho.
FULL MISSION: 3 terminals, 3 reagents, two-Agent biometric synchronization.|Misión completa: 3 terminales, 3 reactivos y sincronización biométrica de dos Agentes.
Online Hacker authority.|Eres el Hacker.
Online Field Agent.|Eres Agente de campo.
RED ALERT: complete objectives and reach extraction.|Alerta roja: cumple los objetivos y llega a la extracción.
Extraction locked until all objectives are complete.|La extracción está bloqueada hasta cumplir los objetivos.
Walk through the open exit airlock in Dispatch.|Cruza la esclusa de salida abierta en Despacho.
The Field Agent must walk through the exit airlock.|El Agente debe cruzar la esclusa de salida.
ESCAPE COMPLETE|Escape completado
INTERCEPTED: returned to Intake. Your container was lost. Use cover and coordinate with the Hacker.|Interceptado: vuelves a Admisión y pierdes el contenedor. Usa coberturas y habla con el Hacker.
Chemical delivered.|Reactivo entregado.
* request queued. Tab to Hacker view and press START on it.|Petición de {0} en cola. En la vista Hacker pulsa INICIAR.
* complete.|{0}: completado.
* broke during transport.|{0} se rompió en el transporte.
* opened.|{0}: abierta.
* closed.|{0}: cerrada.
Carrying *. Deliver to extraction.|Llevas {0}. Entrégalo en la extracción.
Intake terminal|Terminal de Admisión
Archive terminal|Terminal de Archivo
Containment terminal|Terminal de Contención
Analysis reagent|Reactivo de Análisis
Bioprocess reagent|Reactivo de Bioproceso
Maximum-purity reagent|Reactivo de máxima pureza
Dispatch extraction|Extracción de Despacho
Intake airlock|Esclusa de Admisión
Bioprocess airlock|Esclusa de Bioproceso
Containment airlock|Esclusa de Contención
Exit airlock|Esclusa de salida
Match running|Partida en curso
Hacker authority|eres el Hacker
Connected — set Ready|Conectado — pulsa Listo
Connected|Conectado
set Ready|pulsa Listo
Connected as Field Agent|Conectado como Agente de campo
Mission complete|Misión completada
Host lost — match ended|Anfitrión perdido — partida terminada
Creating private session…|Creando sala privada…
Joining private session…|Entrando en la sala…
Signing in…|Iniciando sesión…
Private session ready — code *|Sala lista — código {0}
Cancelled. Create a room or join with a code.|Cancelado. Crea una sala o únete con un código.
Offline short mission. Close this panel to play.|Misión corta sin conexión. Cierra este panel para jugar.
Connection interrupted — reconnect within 60 seconds|Conexión interrumpida — reconecta en 60 segundos
No internet connection. Reconnect to the internet, then try again.|Sin conexión a internet. Reconéctate e inténtalo de nuevo.
That room is full (4 players). Wait for a free slot or create your own room.|La sala está llena (4 jugadores). Espera o crea la tuya.
That match has already started. Ask the host to return to the lobby.|La partida ya empezó. Pide al anfitrión que vuelva a la sala.
No open room has that code. Check it, or ask the host for a new one (a code expires when the host leaves).|No hay ninguna sala con ese código. Revísalo o pide uno nuevo.
Enter a session code.|Escribe un código de sala.
TEAM|Equipo
The host is the Hacker. Joining players are Field Agents.|El anfitrión es el Hacker. Los demás son Agentes de campo.
Two players in total: short mission. Three or four: full mission with the biometric switch.|Dos jugadores: misión corta. Tres o cuatro: misión completa con interruptor biométrico.
The Hacker sees the tactical map, cameras and door controls. Field Agents move inside the lab.|El Hacker ve el mapa, las cámaras y las puertas. Los Agentes recorren el laboratorio.
FIELD AGENT CONTROLS|Controles del Agente
MISSION|Misión
1. Field Agents request Intake and Archive terminals. The Hacker presses START and enters a 3-symbol code.|1. Los Agentes piden las terminales de Admisión y Archivo. El Hacker pulsa INICIAR e introduce un código de 3 símbolos.
2. Start the Analysis chemistry station and enter the reagent sequence from the Hacker.|2. Activa la estación de Análisis e introduce la secuencia que te dicte el Hacker.
3. Carry the container to the Dispatch pad, then walk through the exit airlock.|3. Lleva el contenedor a Despacho y cruza la esclusa de salida.
Crouching and a switched-off flashlight make you harder to see. Guards hear running and broken containers.|Agacharte y apagar la linterna te ocultan mejor. Los guardias oyen carreras y roturas.
Full alert starts a 120 second countdown. Finish the objectives and get every Agent out.|La alerta total inicia una cuenta atrás de 120 segundos. Cumple los objetivos y saca a todos.
MENU KEYS|Teclas de menú
Escape pause    F1 mission briefing    F8 session panel    F10 settings (again to close)|Esc pausa    F1 instrucciones    F8 sesión    F10 ajustes (otra vez para cerrar)
START a queued terminal, then enter its 3-symbol code (click or keys 1-4) within 9 seconds.|INICIA una terminal en cola e introduce su código de 3 símbolos (clic o 1-4) en 9 segundos.
Authorize chemistry, watch the map and cameras, control doors and guide the Agents.|Autoriza la química, vigila mapa y cámaras, controla puertas y guía a los Agentes.
ONLINE PAUSE|Pausa en línea
The pause menu is local. The mission does not stop for other players.|La pausa es local. La misión no se detiene para los demás.
HACKER MODE // Press Tab to return to the Field Agent.|Modo Hacker // pulsa Tab para volver al Agente.
FIELD AGENT MODE // Press Tab to open the Hacker tools.|Modo Agente // pulsa Tab para abrir las herramientas del Hacker.
Press Tab to return to the Field Agent.|Pulsa Tab para volver al Agente.
Press Tab to open the Hacker tools.|Pulsa Tab para abrir las herramientas del Hacker.
HACKER MODE|Modo Hacker
FIELD AGENT MODE|Modo Agente de campo
Bioprocess and containment inactive.|Bioproceso y contención inactivos.
two distinct Agents synchronize biometrics.|dos Agentes distintos sincronizan la biometría.
PCs *|PCs {0}
CHEM *|Química {0}
SWITCH *|Interruptor {0}
BREAKS *|Roturas {0}
WAITING|En espera
*: OPEN|{0}: abierta
*: CLOSED|{0}: cerrada
Chaser [Chaser] *|Perseguidor: {0}
Ambusher [Ambusher] *|Emboscador: {0}
Flanker [Flanker] *|Flanqueador: {0}
Patrol Specialist [PatrolSpecialist] *|Especialista: {0}
Patrol|Patrullando
Suspicious|Sospecha
Investigating|Investigando
Chasing|Persiguiendo
Searching|Buscando
RedAlert|Alerta roja
SHORT MISSION RESTARTED // Request the Intake hack. Tab opens the Hacker tools.|Misión corta reiniciada // pide el hackeo de Admisión. Tab abre las herramientas del Hacker.
SHORT MISSION RESTARTED|Misión corta reiniciada
Request the Intake hack. Tab opens the Hacker tools.|Pide el hackeo de Admisión. Tab abre las herramientas del Hacker.
ESCAPE FAILED|Escape fallido
ONE HACKER, TWO OR THREE FIELD AGENTS|Un Hacker y dos o tres Agentes de campo
ONE PLAYER, BOTH ROLES|Un jugador, los dos roles
1. Visit Intake and Archive. Press * at each terminal to request the hack.|1. Visita Admisión y Archivo. Pulsa {0} en cada terminal para pedir el hackeo.
2. Press TAB for the Hacker tools, press START on the queued terminal and enter the 3-symbol code (keys 1-4) before it times out.|2. Pulsa Tab, pulsa INICIAR en la terminal en cola e introduce el código de 3 símbolos (teclas 1-4) antes de que se agote el tiempo.
3. At Analysis, request synthesis with *. Open the Hacker view, authorize it and read the recipe.|3. En Análisis pide la síntesis con {0}. En la vista Hacker autorízala y lee la receta.
4. Back as the Field Agent, enter the reagents: * Alpha / * Beta / * Gamma.|4. De vuelta como Agente, introduce los reactivos: {0} Alfa / {1} Beta / {2} Gamma.
5. Pick up the container with *. Walk it to Dispatch. Sprint and impacts break it. Deliver with *.|5. Recoge el contenedor con {0}. Llévalo andando a Despacho: correr y los golpes lo rompen. Entrégalo con {1}.
6. Finish both hacks and the delivery. Red Alert gives 120 seconds: walk through the open exit airlock in Dispatch.|6. Termina los dos hackeos y la entrega. La alerta roja da 120 segundos: cruza la esclusa de salida en Despacho.
Bioprocess, the containment reagent and the two-Agent switch need the full mission.|Bioproceso, el reactivo de contención y el interruptor de dos Agentes requieren la misión completa.
1. Request terminal hacks at the three terminals with *. The Hacker starts each one by solving a 3-symbol sequence lock.|1. Pide el hackeo en las tres terminales con {0}. El Hacker inicia cada una resolviendo un código de 3 símbolos.
2. Request synthesis at Analysis and Bioprocess. The Hacker authorizes and reads the recipe.|2. Pide la síntesis en Análisis y Bioproceso. El Hacker la autoriza y lee la receta.
3. Enter reagents: * Alpha / * Beta / * Gamma. A wrong input resets the sequence.|3. Introduce los reactivos: {0} Alfa / {1} Beta / {2} Gamma. Un error reinicia la secuencia.
4. Carry containers to Dispatch. WALK. Sprint, impacts and * break them.|4. Lleva los contenedores a Despacho ANDANDO. Correr, los golpes y {0} los rompen.
5. Two distinct Agents activate the containment consoles, then synthesize the special reagent.|5. Dos Agentes distintos activan las consolas de contención y después sintetizan el reactivo especial.
6. Finish every objective. Red Alert gives 120 seconds: every Agent walks through the Dispatch exit airlock.|6. Cumple todos los objetivos. La alerta roja da 120 segundos: todos los Agentes cruzan la esclusa de salida.
MOVE  *|Mover  {0}
SPRINT *|Correr {0}
CROUCH *|Agacharse {0}
INTERACT *|Interactuar {0}
LIGHT *|Linterna {0}
SETTINGS F10|Ajustes F10
TAB Field Agent / Hacker|Tab Agente / Hacker
TAB offline Hacker tools|Tab herramientas Hacker (sin conexión)
F9 restart short mission|F9 reiniciar misión corta
F1 close briefing|F1 cerrar instrucciones
F8 session|F8 sesión
* request was not accepted by the hack queue.|La cola no aceptó la petición de {0}.
* moved to the top of the queue.|{0} pasa al principio de la cola.
* request cancelled.|Petición de {0} cancelada.
Hacker processing *|Hacker procesando {0}
* returned to queue.|{0} vuelve a la cola.
* is already delivered.|{0} ya está entregado.
* container is already in transit.|El contenedor de {0} ya está en camino.
* is ready. Interact to carry it.|{0} está listo. Interactúa para llevarlo.
* is authorized. Enter the reagent sequence.|{0} autorizado. Introduce la secuencia.
* request is already pending.|La petición de {0} ya está pendiente.
* request sent. Tab to Hacker view and authorize it.|Petición de {0} enviada. Autorízala en la vista Hacker.
* authorized. Read the sequence, then enter the reagents as the Field Agent.|{0} autorizado. Lee la secuencia e introduce los reactivos como Agente.
* synthesized. Interact to carry.|{0} sintetizado. Interactúa para llevarlo.
* accepted reagent.|{0}: reactivo aceptado.
* rejected the sequence; progress reset.|{0} rechazó la secuencia; vuelve a empezar.
* is not ready to carry.|{0} aún no se puede llevar.
You already carry a container. Deliver it at Dispatch first.|Ya llevas un contenedor. Entrégalo primero en Despacho.
* is already hacked. No new request is needed.|{0} ya está hackeada.
* is being processed by the Hacker. Wait for completion.|El Hacker está procesando {0}. Espera.
* request is already in the queue.|La petición de {0} ya está en la cola.
the Hacker is entering the code.|el Hacker está introduciendo el código.
*: the Hacker is entering the code.|{0}: el Hacker está introduciendo el código.
wrong symbol rejected, entry reset. Mistakes *.|símbolo incorrecto, se reinicia. Errores {0}.
aborted. The request stays queued.|abortado. La petición sigue en cola.
Biometric synchronization failed.|Falló la sincronización biométrica.
Two-Man Switch complete. Maximum-purity station unlocked.|Interruptor completado. Estación de máxima pureza desbloqueada.
* blocked by an actor in the doorway.|{0}: hay alguien en la puerta.
* remote control accepted.|{0}: orden remota aceptada.
Move  *|Mover  {0}
Interact  *|Interactuar  {0}
Flashlight  *|Linterna  {0}
Sprint  *|Correr  {0}
Crouch  *|Agacharse  {0}
* or *|{0} o {1}
Reagents  *|Reactivos  {0}
Break or drop container  *|Romper o soltar contenedor  {0}
";
    }

    // Attaches the translator to every text, including screens built later.
    public sealed class LocalizationBinder : MonoBehaviour, ITextPreprocessor
    {
        private float nextScan;

        public string PreprocessText(string text) => Localization.Translate(text);

        private void OnEnable() => Localization.Changed += Refresh;
        private void OnDisable() => Localization.Changed -= Refresh;

        private void LateUpdate()
        {
            if (Time.unscaledTime < nextScan) return;
            nextScan = Time.unscaledTime + .25f;
            Bind(false);
        }

        private void Refresh() => Bind(true);

        private void Bind(bool reparse)
        {
            foreach (TMP_Text text in FindObjectsByType<TMP_Text>(FindObjectsInactive.Include))
            {
                bool added = !ReferenceEquals(text.textPreprocessor, this);
                if (!added && !reparse) continue;
                // Never rewrite what the player is typing.
                TMP_InputField input = text.GetComponentInParent<TMP_InputField>(true);
                if (input != null && input.textComponent == text) continue;
                text.textPreprocessor = this;
                // Spanish runs longer than English: let it shrink instead of clipping.
                if (Localization.Language == GameLanguage.Spanish)
                {
                    if (!text.enableAutoSizing) { text.fontSizeMax = text.fontSize; text.enableAutoSizing = true; text.fontSizeMin = text.fontSize; }
                    text.fontSizeMin = Mathf.Min(text.fontSizeMin, text.fontSizeMax * .65f);
                }
                if (text.isActiveAndEnabled) text.ForceMeshUpdate(false, true);
                else text.havePropertiesChanged = true;
            }
        }
    }
}

using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Línea de guion de ANDES-BOT: subtítulo (text) y texto para la voz (voice).</summary>
[Serializable]
public class VoiceLine
{
    public string id;
    [TextArea] public string text;
    [TextArea] public string voice;
}

[Serializable]
public class EvidenceInfo
{
    public string id;
    public int number;
    public string tag;
    public string title;
    public string shortLabel;
    [TextArea] public string description;
    [TextArea] public string forensic;
    [TextArea] public string defenseHint;
    public string voiceId;
}

[Serializable]
public class DefenseInfo
{
    public string id;
    public string title;
    public string shortLabel;
    [TextArea] public string description;
    public string voiceId;
}

[Serializable]
public class CinemaShot
{
    public string title;
    public string voiceId;
    public Vector3 rigPosition;
    public Vector3 lookAt;
    public Vector3 lookAt2;      // segunda mirada opcional (si es distinta de Vector3.zero)
    public string emotion;       // happy | curious | worried | alert | hope
    public string evt;           // evento visual que se dispara en la toma
}

/// <summary>
/// ScenarioData (ScriptableObject): textos, fechas, cifras, evidencias, defensas, tomas y guion de voz
/// del Escenario 1 · Oficina de Pagos del BANCO ANDINO. Todo el contenido narrativo vive aquí.
/// </summary>
[CreateAssetMenu(fileName = "Escenario01_BancoAndino", menuName = "ANDES-SIM/Datos del Escenario")]
public class ScenarioData : ScriptableObject
{
    [Header("Escenario")]
    public string scenarioNumber = "ESCENARIO 01";
    public string scenarioName = "Oficina de Pagos · Banco Andino";
    public string dateText = "29 de enero de 2015";
    public string weekdayText = "jueves";
    public string bankName = "BANCO ANDINO";

    [Header("Personajes y sistemas")]
    public string employeeName = "Carla Mendoza";
    public string employeeEmail = "cmendoza@bancoandino.pe";
    public string terminalId = "SWIFT-TERM-01";
    public string mailClient = "ANDES-MAIL v2.4";
    public string senderName = "Rasel Ahlam";
    public string senderEmail = "rasel.ahlam.hr@mail-jobs-external.org";
    public string attachmentName = "Curriculum_RaselAhlam.pdf.exe";
    public string attachmentSize = "284 KB";
    public string shortLink = "bit.ly/cv-rasel-download";

    [Header("Cifras")]
    public int mailboxCount = 16;
    public int infectedPcs = 3;
    public int evidenceTotal = 5;
    public int defenseTotal = 3;
    public string riskText = "US$ 951 millones";
    public string riskShort = "US$ 951 M";

    [Header("Contenido")]
    public List<EvidenceInfo> evidences = new List<EvidenceInfo>();
    public List<DefenseInfo> defenses = new List<DefenseInfo>();
    public List<CinemaShot> shots = new List<CinemaShot>();
    public List<VoiceLine> lines = new List<VoiceLine>();
    public List<string> credits = new List<string>();

    Dictionary<string, VoiceLine> _lineMap;

    // ------------------------------------------------------------------ consultas
    public VoiceLine Line(string id)
    {
        if (_lineMap == null || _lineMap.Count != lines.Count)
        {
            _lineMap = new Dictionary<string, VoiceLine>();
            foreach (var l in lines) _lineMap[l.id] = l;
        }
        VoiceLine v;
        return _lineMap.TryGetValue(id, out v) ? v : null;
    }

    public string Text(string id)
    {
        var l = Line(id);
        return l != null ? l.text : "";
    }

    public EvidenceInfo GetEvidence(string id)
    {
        foreach (var e in evidences) if (e.id == id) return e;
        return null;
    }

    public DefenseInfo GetDefense(string id)
    {
        foreach (var d in defenses) if (d.id == id) return d;
        return null;
    }

    // ------------------------------------------------------------------ datos por defecto
    public static ScenarioData CreateDefault()
    {
        var d = CreateInstance<ScenarioData>();
        d.name = "Escenario01_BancoAndino";
        d.Fill();
        return d;
    }

    static VoiceLine L(string id, string text, string voice = null)
    {
        return new VoiceLine { id = id, text = text, voice = voice ?? "" };
    }

    public void Fill()
    {
        evidences = new List<EvidenceInfo>
        {
            new EvidenceInfo {
                id = "ev_remitente", number = 1, tag = "SEÑAL 1 · REMITENTE EXTERNO",
                title = "Señal 1 – Remitente Externo", shortLabel = "Señal 1: Remitente externo",
                description = "Correo de Rasel Ahlam (rasel.ahlam.hr@mail-jobs-external.org) enviado con copia a 16 buzones internos del banco, sin filtro Sandbox.",
                forensic = "DE:  rasel.ahlam.hr@mail-jobs-external.org\nCC:  16 buzones internos\nDominio externo no verificado · adjunto ejecutable\nFiltro Sandbox: DESACTIVADO (2016)",
                defenseHint = "Defensa 2026: la Cápsula de Cuarentena Sandbox retiene el correo externo antes de que llegue a los 16 buzones.",
                voiceId = "ev_remitente" },
            new EvidenceInfo {
                id = "ev_ingenieria", number = 2, tag = "SEÑAL 2 · INGENIERÍA SOCIAL",
                title = "Señal 2 – Ingeniería Social", shortLabel = "Señal 2: Ingeniería social",
                description = "El mensaje pide «Habilitar contenido / Macros» para ver sus supuestas referencias bancarias. Apela a la urgencia y a la curiosidad para que la víctima ejecute el código por su cuenta.",
                forensic = "Frase clave: «descargue mi hoja de vida hoy mismo y presione Habilitar contenido / Macros»\nTécnica: ingeniería social · señuelo de empleo\nObjetivo: ejecutar código malicioso oculto",
                defenseHint = "Defensa 2026: el Sandbox detona el archivo aislado; aunque la persona haga clic, nada toca la red del banco.",
                voiceId = "ev_ingenieria" },
            new EvidenceInfo {
                id = "ev_doble_ext", number = 3, tag = "SEÑAL 3 · DOBLE EXTENSIÓN",
                title = "Señal 3 – Doble Extensión", shortLabel = "Señal 3: Doble extensión",
                description = "El adjunto Curriculum_RaselAhlam.pdf.exe (284 KB) parece un PDF, pero es un ejecutable. Llega oculto detrás de un enlace acortado.",
                forensic = "Archivo:  Curriculum_RaselAhlam.pdf.exe\nTamaño:   284 KB\nExtensión real: .exe (ejecutable)\nEnlace:   https://bit.ly/cv-rasel-download",
                defenseHint = "Defensa 2026: la cuarentena analiza el .pdf.exe en un entorno aislado y bloquea la doble extensión.",
                voiceId = "ev_doble_ext" },
            new EvidenceInfo {
                id = "ev_postit", number = 4, tag = "EVIDENCIA 4 · CREDENCIALES",
                title = "Post-It de Credenciales", shortLabel = "Post-It con contraseñas",
                description = "Nota física con contraseñas escritas, pegada en el monitor de Carla Mendoza (cmendoza@bancoandino.pe). Cualquiera que pase puede copiarlas.",
                forensic = "usr:  cmendoza\npass: Andino2015*\nRiesgo: credenciales SWIFT expuestas, sin segundo factor",
                defenseHint = "Defensa 2026: el Escudo Gestor de Claves + MFA elimina el Post-It y exige un segundo factor.",
                voiceId = "ev_postit" },
            new EvidenceInfo {
                id = "ev_switch", number = 5, tag = "EVIDENCIA 5 · RED SIN SEGMENTAR",
                title = "Switch de Red sin Segmentar", shortLabel = "Switch de red sin segmentar",
                description = "Conexión directa, sin aislamiento, entre las PCs administrativas y la red crítica de transferencias SWIFT. Un equipo infectado puede llegar hasta los servidores de pagos.",
                forensic = "VLAN única: oficina + SWIFT\nFirewall interno: AUSENTE\nSegmentación: NINGUNA\nRuta directa: PC administrativa → red SWIFT",
                defenseHint = "Defensa 2026: el Firewall de Aislamiento sella el Switch y separa las PCs de la red SWIFT.",
                voiceId = "ev_switch" }
        };

        defenses = new List<DefenseInfo>
        {
            new DefenseInfo { id = "def_sandbox", title = "Cápsulas de Cuarentena Sandbox", shortLabel = "Cuarentena Sandbox",
                description = "Atrapan el correo y detonan el .pdf.exe en un entorno aislado.", voiceId = "def_sandbox" },
            new DefenseInfo { id = "def_mfa", title = "Escudo Gestor de Claves + MFA", shortLabel = "Escudo Claves + MFA",
                description = "Asegura el puesto de Carla eliminando el riesgo del Post-It.", voiceId = "def_mfa" },
            new DefenseInfo { id = "def_firewall", title = "Firewall de Aislamiento", shortLabel = "Firewall de Aislamiento",
                description = "Sella el Switch SWIFT con un escudo azul/verde.", voiceId = "def_firewall" }
        };

        // Posiciones del rig (suelo) y puntos de mira, coherentes con OfficeWorld.
        shots = new List<CinemaShot>
        {
            new CinemaShot { title = "Inmersión por el Portal Cuántico", voiceId = "toma1",
                rigPosition = new Vector3(0f, 0f, -5.5f), lookAt = new Vector3(0f, 1.8f, 3f),
                emotion = "happy", evt = "PORTAL_INTRO" },
            new CinemaShot { title = "El Señuelo de «Rasel Ahlam» (16 Buzones)", voiceId = "toma2",
                rigPosition = new Vector3(0f, 0f, 2.9f), lookAt = new Vector3(0f, 1.4f, 9f),
                emotion = "curious", evt = "ENVELOPES_FLY" },
            new CinemaShot { title = "El Clic Fatal en el Puesto de Carla", voiceId = "toma3",
                rigPosition = new Vector3(-6.6f, 0f, 1.2f), lookAt = new Vector3(-8.3f, 1.5f, 1.2f),
                emotion = "worried", evt = "FATAL_CLICK" },
            new CinemaShot { title = "Credenciales en Post-It y Secuestro de Red", voiceId = "toma4",
                rigPosition = new Vector3(-6.6f, 0f, 1.2f), lookAt = new Vector3(-8.3f, 1.05f, 1.95f),
                lookAt2 = new Vector3(2f, 0.1f, 0f),
                emotion = "alert", evt = "CABLE_INFECT" },
            new CinemaShot { title = "Apertura del Backdoor Lazarus", voiceId = "toma5",
                rigPosition = new Vector3(6.3f, 0f, 2.5f), lookAt = new Vector3(9.2f, 1.6f, 2.5f),
                emotion = "alert", evt = "BACKDOOR_OPEN" },
            new CinemaShot { title = "Pulso Temporal: ¡Toma el Control en VR!", voiceId = "toma6",
                rigPosition = new Vector3(-6.6f, 0f, 1.2f), lookAt = new Vector3(-8.3f, 1.5f, 1.2f),
                emotion = "hope", evt = "EMP_REWIND" }
        };

        lines = new List<VoiceLine>
        {
            // ---- Portal Cuántico
            L("welcome", "¡Hola! Soy ANDES-BOT, tu asistente de seguridad del Banco Andino. Bienvenido al Escenario 1: la Oficina de Pagos Internacionales. Hoy es jueves 29 de enero de 2015.",
              "¡Hola! Soy Andes Bot, tu asistente de seguridad del Banco Andino. Bienvenido al Escenario uno: la Oficina de Pagos Internacionales. Hoy es jueves, veintinueve de enero de dos mil quince."),
            L("welcome2", "Vas a vivir cómo un correo falso de «Rasel Ahlam» abrió la puerta a un ataque contra la red SWIFT. Elige tu modo y mira la recreación en 6 tomas, o salta directo a la simulación.",
              "Vas a vivir cómo un correo falso de Rasel Alam abrió la puerta a un ataque contra la red Suift. Elige tu modo y mira la recreación en seis tomas, o salta directo a la simulación."),
            L("gaze_help", "Para activar cualquier botón solo mírelo fijamente: la retícula se llena en 1.1 segundos y se activa sola.",
              "Para activar cualquier botón, solo míralo fijamente: la retícula se llena en un segundo y una décima, y se activa sola."),
            L("mode_attack", "Modo Ataque 2016: sin filtro Sandbox ni MFA, abrir el archivo Curriculum_RaselAhlam.pdf.exe infecta 3 estaciones y abre el Backdoor hacia la red SWIFT.",
              "Modo Ataque dos mil dieciséis: sin filtro sándbox ni eme efe a, abrir el archivo Curriculum Rasel Alam punto pe de efe punto exe infecta tres estaciones y abre una puerta trasera hacia la red Suift."),
            L("mode_defense", "¡Modo Defensa 2026 desplegado! Aparecieron 3 controles 3D: Cuarentena Sandbox, Escudo de Claves con MFA y Firewall de Aislamiento. Míralos para activarlos.",
              "¡Modo Defensa dos mil veintiséis desplegado! Aparecieron tres controles tridimensionales: Cuarentena sándbox, Escudo de Claves con eme efe a, y Fáirwol de Aislamiento. Míralos para activarlos."),

            // ---- Acto 1: 6 tomas
            L("toma1", "Viajemos al jueves 29 de enero de 2015. Observa los puestos operativos, los cables en el suelo y nuestro Switch central de red.",
              "Viajemos al jueves veintinueve de enero de dos mil quince. Observa los puestos operativos, los cables en el suelo y nuestro suich central de red."),
            L("toma2", "A las 09:42 de la mañana, 16 trabajadores recibieron un correo amable de «Rasel Ahlam» buscando empleo. Mira cómo los sobres holográficos cruzan la oficina e impactan en los monitores.",
              "A las nueve y cuarenta y dos de la mañana, dieciséis trabajadores recibieron un correo amable de Rasel Alam buscando empleo. Mira cómo los sobres holográficos cruzan la oficina e impactan en los monitores."),
            L("toma3", "Aquí trabajaba Carla Mendoza, operadora SWIFT. Sin filtro Sandbox, al menos 3 computadoras intentaron abrir el archivo Curriculum_RaselAhlam.pdf.exe. ¡Un solo clic bastó para comprometer su estación!",
              "Aquí trabajaba Carla Mendoza, operadora Suift. Sin filtro sándbox, al menos tres computadoras intentaron abrir el archivo Curriculum Rasel Alam punto pe de efe punto exe. ¡Un solo clic bastó para comprometer su estación!"),
            L("toma4", "¡Mira ese Post-It amarillo con las credenciales anotadas a la vista! Mientras tanto, pulsos rojos de infección viajan por los cables del suelo directamente hacia el Switch de red.",
              "¡Mira ese Post it amarillo con las credenciales anotadas a la vista! Mientras tanto, pulsos rojos de infección viajan por los cables del suelo directamente hacia el suich de red."),
            L("toma5", "¡Alerta roja! Sobre el Switch central se abre una puerta trasera silenciosa. Lazarus obtiene acceso interno para espiar durante todo un año antes de intentar robar 951 millones de dólares.",
              "¡Alerta roja! Sobre el suich central se abre una puerta trasera silenciosa. Lázarus obtiene acceso interno para espiar durante todo un año, antes de intentar robar novecientos cincuenta y un millones de dólares."),
            L("toma6", "Lanzo un pulso electromagnético para rebobinar la escena. Ahora tú tienes el mando: explora las 5 evidencias con tu mirada y alterna entre Modo Ataque 2016 y Modo Defensa 2026.",
              "Lanzo un pulso electromagnético para rebobinar la escena. Ahora tú tienes el mando: explora las cinco evidencias con tu mirada y alterna entre Modo Ataque dos mil dieciséis y Modo Defensa dos mil veintiséis."),

            // ---- Teletransporte
            L("tp_portal", "Portal Cuántico de Entrada. Desde aquí puedes cambiar de modo o volver a empezar.", null),
            L("tp_carla", "Puesto de Carla Mendoza, terminal SWIFT cero uno. Mira su monitor: tiene abierto el correo de Rasel Ahlam y un Post-It pegado en la pantalla.",
              "Puesto de Carla Mendoza, terminal Suift cero uno. Mira su monitor: tiene abierto el correo de Rasel Alam y un Post it pegado en la pantalla."),
            L("tp_analistas", "Zona de Analistas: 16 buzones internos recibieron copia del correo malicioso. Mira cualquier estación para ver su buzón.",
              "Zona de Analistas: dieciséis buzones internos recibieron copia del correo malicioso. Mira cualquier estación para ver su buzón."),
            L("tp_switch", "Switch de Red SWIFT. Este rack conecta las PCs de la oficina con la red crítica de transferencias.",
              "Suich de Red Suift. Este rack conecta las pe ces de la oficina con la red crítica de transferencias."),
            L("mail_hint", "Marca las tres señales de phishing del correo: el remitente, el mensaje y el archivo adjunto.", null),

            // ---- Evidencias
            L("ev_remitente", "Señal 1, remitente externo: Rasel Ahlam escribe desde un dominio no verificado y envió el mensaje con copia a 16 buzones internos, sin pasar por ningún filtro Sandbox.",
              "Señal uno, remitente externo: Rasel Alam escribe desde un dominio no verificado, y envió el mensaje con copia a dieciséis buzones internos, sin pasar por ningún filtro sándbox."),
            L("ev_ingenieria", "Señal 2, ingeniería social: el mensaje pide presionar «Habilitar contenido o Macros» para ver sus referencias bancarias. Es un truco para que la víctima ejecute el código por sí misma.",
              "Señal dos, ingeniería social: el mensaje pide presionar Habilitar contenido o Macros para ver sus referencias bancarias. Es un truco para que la víctima ejecute el código por sí misma."),
            L("ev_doble_ext", "Señal 3, doble extensión: el adjunto parece un PDF, pero termina en punto exe. Es un ejecutable de 284 kilobytes, escondido detrás de un enlace acortado.",
              "Señal tres, doble extensión: el adjunto parece un pe de efe, pero termina en punto exe. Es un ejecutable de doscientos ochenta y cuatro kilobytes, escondido detrás de un enlace acortado."),
            L("ev_postit", "Evidencia 4: una nota física con contraseñas, pegada en el monitor de Carla Mendoza. Cualquiera que pase por la oficina puede leer y copiar sus credenciales SWIFT.",
              "Evidencia cuatro: una nota física con contraseñas, pegada en el monitor de Carla Mendoza. Cualquiera que pase por la oficina puede leer y copiar sus credenciales Suift."),
            L("ev_switch", "Evidencia 5: el Switch no está segmentado. Las PCs administrativas tienen conexión directa con la red de transferencias SWIFT, así que un solo equipo infectado llega hasta los pagos.",
              "Evidencia cinco: el suich no está segmentado. Las pe ces administrativas tienen conexión directa con la red de transferencias Suift, así que un solo equipo infectado llega hasta los pagos."),

            // ---- Ataque y defensa
            L("attack_exec", "¡BRECHA EJECUTADA! El archivo malicioso infectó 3 estaciones, los paquetes rojos viajan al Switch y se abrió el Backdoor hacia la red SWIFT. Hay 951 millones de dólares en riesgo.",
              "¡Brecha ejecutada! El archivo malicioso infectó tres estaciones, los paquetes rojos viajan al suich y se abrió una puerta trasera hacia la red Suift. Hay novecientos cincuenta y un millones de dólares en riesgo."),
            L("def_sandbox", "¡Cuarentena Sandbox activada! Las cápsulas atraparon el correo y el archivo .pdf.exe detonó en un entorno aislado, sin tocar la red del banco.",
              "¡Cuarentena sándbox activada! Las cápsulas atraparon el correo y el archivo punto pe de efe punto exe detonó en un entorno aislado, sin tocar la red del banco."),
            L("def_mfa", "¡Escudo Gestor de Claves con MFA desplegado! El Post-It dejó de ser un riesgo: las credenciales ya no están a la vista.",
              "¡Escudo Gestor de Claves con eme efe a desplegado! El Post it dejó de ser un riesgo: las credenciales ya no están a la vista."),
            L("def_firewall", "¡Firewall de Aislamiento activado! El Switch quedó sellado: ninguna PC de la oficina puede alcanzar la red SWIFT.",
              "¡Fáirwol de Aislamiento activado! El suich quedó sellado: ninguna pe ce de la oficina puede alcanzar la red Suift."),
            L("all_evidence", "¡Excelente! Reuniste las 5 evidencias. Cuando quieras ver tu resultado, mira el botón Finalizar Escenario.",
              "¡Excelente! Reuniste las cinco evidencias. Cuando quieras ver tu resultado, mira el botón Finalizar Escenario."),
            L("all_defense", "¡Las 3 defensas están activas! Cero PCs infectadas y cero dólares perdidos. Cuando quieras, finaliza el escenario.",
              "¡Las tres defensas están activas! Cero pe ces infectadas y cero dólares perdidos. Cuando quieras, finaliza el escenario."),

            // ---- Final
            L("final_attack", "Resultado en Modo Ataque: el correo infectó 3 PCs y dejó 951 millones de dólares en riesgo. Prueba ahora el Modo Defensa 2026 y mira la diferencia.",
              "Resultado en Modo Ataque: el correo infectó tres pe ces y dejó novecientos cincuenta y un millones de dólares en riesgo. Prueba ahora el Modo Defensa dos mil veintiséis y mira la diferencia."),
            L("final_defense", "Resultado en Modo Defensa: cero PCs infectadas y cero dólares perdidos. Los 3 controles cambiaron el final de la historia.",
              "Resultado en Modo Defensa: cero pe ces infectadas y cero dólares perdidos. Los tres controles cambiaron el final de la historia."),
            L("final_partial", "Terminaste el escenario. Revisa tu resumen y vuelve a intentarlo para completar las 5 evidencias y los 3 controles.",
              "Terminaste el escenario. Revisa tu resumen y vuelve a intentarlo para completar las cinco evidencias y los tres controles."),
            L("credits", "Estos son los recursos y créditos utilizados en este escenario.", null),
            L("restart", "Reiniciando el escenario. ¡Vamos otra vez!", null)
        };

        credits = new List<string>
        {
            "ANDES-SIM VR · Escenario 01 · Oficina de Pagos del BANCO ANDINO (entidad ficticia).",
            "Caso basado en el robo al Banco de Bangladesh (2016) y la denuncia del FBI (2018).",
            "Personajes, correos, cuentas y datos: inventados (Ley 29733). Solo simulación defensiva.",
            "Modelos 3D, materiales, texturas, íconos y sonidos: generados por código C# (sin assets de terceros).",
            "Voz de ANDES-BOT: Microsoft Helena (es-ES), síntesis local con System.Speech.",
            "Google Cardboard XR Plugin for Unity 1.36 · Apache-2.0 · Google LLC.",
            "Unity 6 · Universal RP · Input System · UGUI (fuente integrada de Unity).",
            "Asistencia de IA: Antigravity (Google DeepMind) para código y diseño de escena."
        };
    }
}

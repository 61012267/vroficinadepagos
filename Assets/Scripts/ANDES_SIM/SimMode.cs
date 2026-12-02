/// <summary>
/// Modo de simulación del ANDES-SIM (contrato común de todos los escenarios).
/// Ataque = lo que ocurrió en 2016 · Defensa = cómo se detiene con controles de 2026.
/// </summary>
public enum SimMode
{
    Ataque,
    Defensa
}

/// <summary>Fase de la experiencia dentro del Escenario 1.</summary>
public enum GamePhase
{
    Portal,       // Zona 1: bienvenida de ANDES-BOT + selector de modo
    Cinema,       // Acto 1: recreación narrada en 6 tomas
    Interactive,  // Acto 2: simulación dual jugable
    Ended         // Pantalla final
}

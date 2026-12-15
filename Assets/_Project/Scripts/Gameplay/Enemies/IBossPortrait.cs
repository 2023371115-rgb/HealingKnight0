using UnityEngine;

namespace HealingKnight.Gameplay.Enemies
{
    /// <summary>
    /// Un jefe que dice cuál es su CARA (para el cuadro de diálogo y el medallón de la barra del jefe) cuando su dibujo
    /// no cuelga de él: p. ej. la rabia, cuyas cabezas son viriones sueltos que se crean al empezar la pelea.
    /// </summary>
    public interface IBossPortrait
    {
        Sprite Portrait { get; }
    }
}

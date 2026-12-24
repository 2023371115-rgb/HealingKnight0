using HealingKnight.Gameplay.Enemies;
using HealingKnight.Gameplay.Level;
using UnityEditor;
using UnityEngine;

namespace HealingKnight.EditorTools
{
    /// <summary>
    /// COLOCACIÓN de los élites y minijefes de respiratorio, nervioso y circulatorio (dic 2026).
    /// Para no encimarlos con lo que ya había, cada nivel se ALARGA: se abre un tramo nuevo (de 'X' a 'X + extra')
    /// justo antes de su sección final (el jefe o la salida) y esa sección se recorre 'extra' unidades a la derecha.
    /// Los tramos nuevos tienen piso parejo; aquí se ponen sus encuentros, letreros y puntos de regreso.
    /// En la Médula se agrandan dos estaciones entre tramos de surf; en Arterias y venas (vuelo) el dengue detiene la
    /// pantalla como el minijefe de ateroma (no hace falta alargar).
    /// </summary>
    internal partial class SceneSetup
    {
        private const float NarizExtra = 64f, TraqueaExtra = 66f, PulmonesExtra = 90f, AmigdalasExtra = 28f;
        private const float CerebroExtra = 62f, HipocampoExtra = 26f, OjoExtra = 26f;
        private const float BazoExtra = 30f, CorazonExtra = 34f, RinonExtra = 32f;
        private const float MedulaTetanusSpace = 36f, MedulaZosterSpace = 34f;

        // ---------------------------------------------------------------- utilidades

        private EliteEnemy ElitePrefabAt(EnemyHealth prefab, float x, float y, float floorY, float from, float to)
        {
            if (prefab == null) { Debug.LogWarning($"[Setup] Falta el prefab de un élite en x={x}."); return null; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab.gameObject);
            go.transform.SetParent(environment, true);
            go.transform.position = new Vector3(x, y, 0f);
            var elite = go.GetComponent<EliteEnemy>();
            if (elite != null)
            {
                elite.Place(floorY, from, to);
                EditorUtility.SetDirty(elite);
            }
            return elite;
        }

        private MiniBossBase MiniBossPrefabAt(EnemyHealth prefab, float x, float floorY, float from, float to)
        {
            if (prefab == null) { Debug.LogWarning($"[Setup] Falta el prefab de un minijefe en x={x}."); return null; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab.gameObject);
            go.transform.SetParent(environment, true);
            go.transform.position = new Vector3(x, floorY, 0f);
            var boss = go.GetComponent<MiniBossBase>();
            if (boss != null)
            {
                boss.Configure(from, to, floorY);
                EditorUtility.SetDirty(boss);
            }
            return boss;
        }

        // ---------------------------------------------------------------- RESPIRATORIO

        /// <summary>Nariz [x, x+64]: S. aureus con coagulasa (con dos comunes que cubre de fibrina) y el MASTOCITO.</summary>
        private void NarizBody(float x)
        {
            Tip(x + 2f, "COAGULASA", "Un S. aureus con COAGULASA: se envuelve en FIBRINA. Las BOMBAS rompen la cubierta; el ANTIBIÓTICO daña a la bacteria.", FloorY, Signpost.Kind.Warning);
            ElitePrefabAt(prefabs.EliteSAureusCoagulasa, x + 13f, FloorY, FloorY, x + 4f, x + 25f);
            EnemyAt(prefabs.SAureus, x + 18f, FloorY);
            EnemyAt(prefabs.SAureus, x + 22f, FloorY);
            Platform(x + 10f, 2.6f, 2.6f);
            Platform(x + 19f, 3.6f, 2.6f);
            Checkpoint(x + 27f);
            Tip(x + 28f, "ALERGIA", "Más adelante: tu propio MASTOCITO, desbocado por el polen. No se vence a golpes: se CALMA. Ten listo el ANTIHISTAMÍNICO.", FloorY, Signpost.Kind.Warning);
            const float from = 31f, width = 30f;
            MiniBossPrefabAt(prefabs.MiniMastocito, x + from + width * 0.5f, FloorY, x + from, x + from + width);
            EnemyAt(prefabs.Polen, x + from + 4f, FloorY + 3f);
            EnemyAt(prefabs.Polen, x + from + width - 4f, FloorY + 3f);
            Platform(x + from + 5f, 2.6f, 2.6f);
            Platform(x + from + width - 5f, 2.6f, 2.6f);
            Checkpoint(x + 63f);
        }

        /// <summary>Tráquea [x, x+66]: influenza con neuraminidasa y la DIFTERIA.</summary>
        private void TraqueaBody(float x)
        {
            Tip(x + 2f, "NEURAMINIDASA", "INFLUENZA con NEURAMINIDASA: infecta células de la pared que sueltan virus nuevos. El ANTIVIRAL hace que salgan muchos menos; rompe las células infectadas.", FloorY, Signpost.Kind.Warning);
            ElitePrefabAt(prefabs.EliteInfluenzaNeuraminidasa, x + 14f, FloorY + 3.5f, FloorY, x + 4f, x + 25f);
            Platform(x + 9f, 2.6f, 2.6f);
            Platform(x + 18f, 2.6f, 2.6f);
            Checkpoint(x + 28f);
            Tip(x + 29f, "DIFTERIA", "La DIFTERIA arma una membrana gris que cierra la tráquea. Rompe los FOCOS de membrana; busca la ANTITOXINA cuando su toxina te frene.", FloorY, Signpost.Kind.Warning);
            const float from = 32f, width = 30f;
            MiniBossPrefabAt(prefabs.MiniDifteria, x + from + width * 0.5f, FloorY, x + from, x + from + width);
            Platform(x + from + 7f, 2.8f, 2.6f);
            Platform(x + from + width - 7f, 2.8f, 2.6f);
            Checkpoint(x + 65f);
        }

        /// <summary>Pulmones [x, x+90]: neumococo encapsulado, tuberculosis del granuloma y el VSR.</summary>
        private void PulmonesBody(float x)
        {
            Tip(x + 2f, "CÁPSULA", "NEUMOCOCO ENCAPSULADO: la cápsula lo cubre de un lado. Pégale por la ABERTURA (el brillo) o rompe la cápsula con una BOMBA.", FloorY, Signpost.Kind.Warning);
            ElitePrefabAt(prefabs.EliteNeumococoEncapsulado, x + 12f, FloorY, FloorY, x + 4f, x + 21f);
            Platform(x + 8f, 2.6f, 2.6f);
            Platform(x + 16f, 3.4f, 2.6f);
            Checkpoint(x + 23f);
            Tip(x + 24f, "GRANULOMA", "TUBERCULOSIS: se encierra LATENTE en un granuloma. Rompe sus NÓDULOS para abrirlo y completa el TRATAMIENTO con antibiótico.", FloorY, Signpost.Kind.Warning);
            ElitePrefabAt(prefabs.EliteTuberculosisGranuloma, x + 34f, FloorY, FloorY, x + 26f, x + 43f);
            Platform(x + 30f, 2.8f, 2.4f);
            Platform(x + 38f, 2.8f, 2.4f);
            Checkpoint(x + 45f);
            Tip(x + 46f, "VSR", "El VSR FUSIONA células en sincitios con la vida compartida. ¡No dejes que se junten: sepáralas a golpes!", FloorY, Signpost.Kind.Warning);
            const float from = 50f, width = 32f;
            MiniBossPrefabAt(prefabs.MiniVsr, x + from + width * 0.5f, FloorY, x + from, x + from + width);
            Platform(x + from + 8f, 2.6f, 2.6f);
            Platform(x + from + width - 8f, 2.6f, 2.6f);
            Checkpoint(x + 86f);
        }

        /// <summary>Amígdalas [x, x+28]: S. pyogenes imitador y un corazón de verdad para comparar.</summary>
        private void AmigdalasBody(float x)
        {
            Tip(x + 2f, "¿CORAZÓN?", "Ojo: un estreptococo se DISFRAZA de corazón. Los de verdad brillan con destellos y flotan parejo; el falso late a destiempo y a ratos se ve morado.", FloorY, Signpost.Kind.Warning);
            Node("CorazonDeVerdad", x + 6f, FloorY + 1.2f).AddComponent<RewardHeartSpot>().Configure(15f, "¡Corazón de verdad! Fíjate cómo brilla: el imitador no tiene esos destellos.");
            ElitePrefabAt(prefabs.EliteSPyogenesImitador, x + 15f, FloorY, FloorY, x + 5f, x + 25f);
            Platform(x + 11f, 2.6f, 2.4f);
            Platform(x + 20f, 2.6f, 2.4f);
            Checkpoint(x + 27f);
        }

        // ---------------------------------------------------------------- NERVIOSO

        /// <summary>Cerebro [x, x+62]: meningococo de la púrpura y el CISTICERCO.</summary>
        private void CerebroBody(float x)
        {
            Tip(x + 2f, "PÚRPURA", "MENINGOCOCO DE LA PÚRPURA: deja manchas que crecen y, si tardas, llegan refuerzos. Es una urgencia: ¡ANTIBIÓTICO rápido!", FloorY, Signpost.Kind.Warning);
            ElitePrefabAt(prefabs.EliteMeningococoPurpura, x + 13f, FloorY, FloorY, x + 4f, x + 23f);
            Platform(x + 9f, 2.6f, 2.4f);
            Platform(x + 17f, 3.4f, 2.4f);
            Checkpoint(x + 25f);
            Tip(x + 26f, "CISTICERCO", "Un QUISTE flota en el cerebro: la larva de la tenia. Ten listos el ANTIPARASITARIO, el ANTIINFLAMATORIO y el ANTICONVULSIVO: cada uno hace algo distinto.", FloorY, Signpost.Kind.Warning);
            const float from = 29f, width = 30f;
            MiniBossPrefabAt(prefabs.MiniCisticerco, x + from + width * 0.5f, FloorY, x + from, x + from + width);
            Platform(x + from + 6f, 2.6f, 2.6f);
            Platform(x + from + width * 0.5f, 4.6f, 3f);
            Platform(x + from + width - 6f, 2.6f, 2.6f);
            Checkpoint(x + 61f);
        }

        /// <summary>Médula, estación después del tramo 2: TÉTANOS con sus tres fibras (piso y dos plataformas).</summary>
        private void MedulaTetanus(float from, float to)
        {
            Tip(from + 1f, "TÉTANOS", "La toxina del TÉTANOS sube por las fibras nerviosas desde la herida. Cuando una fibra parpadee naranja, ¡cámbiate de fibra!", FloorY, Signpost.Kind.Warning);
            float a = from + 3f, b = to - 2f;
            Platform((a + b) * 0.5f, 2.6f, b - a);
            Platform((a + b) * 0.5f, 5.2f, b - a);
            ElitePrefabAt(prefabs.EliteTetanos, a + 2.4f, FloorY, FloorY, a, b);
            Checkpoint(to - 1f);
        }

        /// <summary>Médula, estación después del tramo 3: VARICELA-ZÓSTER (su ganglio arriba, en la mitad).</summary>
        private void MedulaZoster(float from, float to)
        {
            Tip(from + 1f, "ZÓSTER", "El virus de la VARICELA duerme en un GANGLIO. Al despertar sale en UN solo lado: quédate del lado seguro.", FloorY, Signpost.Kind.Warning);
            float a = from + 3f, b = to - 2f;
            ElitePrefabAt(prefabs.EliteVaricelaZoster, (a + b) * 0.5f, FloorY + 5f, FloorY, a, b);
            Platform(a + 4f, 2.4f, 2.4f);
            Platform(b - 4f, 2.4f, 2.4f);
            Checkpoint(to - 1f);
        }

        /// <summary>Hipocampo [x, x+26]: herpes de la memoria.</summary>
        private void HipocampoBody(float x)
        {
            Tip(x + 2f, "MEMORIA", "El HERPES daña el hipocampo, donde se guardan los recuerdos: te va a esconder el HUD y a confundir. Todo vuelve solo; el ANTIVIRAL lo corrige.", FloorY, Signpost.Kind.Warning);
            ElitePrefabAt(prefabs.EliteHerpesMemoria, x + 14f, FloorY + 3f, FloorY, x + 4f, x + 24f);
            Platform(x + 9f, 2.6f, 2.4f);
            Platform(x + 18f, 3.4f, 2.4f);
            Checkpoint(x + 25f);
        }

        /// <summary>Ojo [x, x+26]: adenovirus del ojo rojo.</summary>
        private void OjoBody(float x)
        {
            Tip(x + 2f, "OJO ROJO", "El ADENOVIRUS te pone el ojo rojo: la vista se enrojece y ves cosas falsas. Las LÁGRIMAS ARTIFICIALES limpian la vista un rato (no curan): ataca entonces.", FloorY, Signpost.Kind.Warning);
            ElitePrefabAt(prefabs.EliteAdenovirus, x + 14f, FloorY + 3f, FloorY, x + 4f, x + 24f);
            Platform(x + 9f, 2.6f, 2.4f);
            Platform(x + 19f, 2.6f, 2.4f);
            Checkpoint(x + 25f);
        }

        // ---------------------------------------------------------------- CIRCULATORIO

        /// <summary>Bazo [x, x+30]: Leishmania con cuatro macrófagos aliados.</summary>
        private void BazoBody(float x)
        {
            Tip(x + 2f, "MACRÓFAGOS", "La LEISHMANIA se esconde DENTRO de tus macrófagos aliados. No les dispares: espera a que salga y dale ANTIPARASITARIO.", FloorY, Signpost.Kind.Warning);
            float[] xs = { x + 6f, x + 12f, x + 19f, x + 25f };
            foreach (float mx in xs)
            {
                if (prefabs.Macrofago == null) break;
                var go = (GameObject)PrefabUtility.InstantiatePrefab(prefabs.Macrofago.gameObject);
                go.transform.SetParent(environment, true);
                go.transform.position = new Vector3(mx, FloorY, 0f);
            }
            ElitePrefabAt(prefabs.EliteLeishmania, x + 15f, FloorY + 2.5f, FloorY, x + 4f, x + 27f);
            Platform(x + 9f, 3f, 2.4f);
            Platform(x + 22f, 3f, 2.4f);
            Checkpoint(x + 29f);
        }

        /// <summary>Corazón [x, x+34]: Coxsackie sobre plataformas de músculo cardiaco que laten.</summary>
        private void CorazonBody(float x)
        {
            Tip(x + 1.5f, "MIOCARDITIS", "El COXSACKIE inflama el músculo del corazón: el LATIDO se altera y las plataformas con él. Ataca cuando el ritmo esté ESTABLE.", FloorY, Signpost.Kind.Warning);
            float[] xs = { x + 8f, x + 14.5f, x + 21f, x + 27.5f };
            for (int i = 0; i < xs.Length; i++)
            {
                if (prefabs.PlataformaCardiaca == null) break;
                var go = (GameObject)PrefabUtility.InstantiatePrefab(prefabs.PlataformaCardiaca.gameObject);
                go.transform.SetParent(environment, true);
                go.transform.position = new Vector3(xs[i], FloorY + 1.2f + (i % 2) * 1.2f, 0f);
            }
            ElitePrefabAt(prefabs.EliteCoxsackie, x + 18f, FloorY + 3.5f, FloorY, x + 4f, x + 31f);
            Checkpoint(x + 33f);
        }

        /// <summary>Riñón [x, x+32]: E. coli de las fimbrias con una corriente que va y viene.</summary>
        private void RinonBody(float x)
        {
            Tip(x + 1.5f, "FIMBRIAS", "E. COLI se pega a la pared con FIMBRIAS y la corriente no se la lleva. Rompe sus ANCLAS y deja que la corriente la estrelle.", FloorY, Signpost.Kind.Warning);
            Current(x + 4f, 0f, 24f, 3.2f, new Vector2(3.6f, 0f), 0.9f);   // va y viene: también te empuja a ti
            ElitePrefabAt(prefabs.EliteEColiFimbrias, x + 14f, FloorY, FloorY, x + 4f, x + 29f);
            Platform(x + 9f, 3.4f, 2.4f);
            Platform(x + 22f, 3.4f, 2.4f);
            Checkpoint(x + 31f);
        }

        /// <summary>Arterias y venas (vuelo): el dengue detiene la pantalla después del ateroma.</summary>
        private void ArteriasBody(float x)
        {
            FlightNote(x - 12f, "NODO: ¡DENGUE adelante! Fugas en los vasos y te recuperas menos. NO uses ANTIINFLAMATORIO (aspirina, ibuprofeno): lo empeora. Busca el SUERO ORAL.");
            float bottom = FemoralBottomY(x), top = FemoralTopY(x);
            EliteEnemy e = ElitePrefabAt(prefabs.EliteDengue, x, (bottom + top) * 0.5f, bottom, x - 9f, x + 9f);
            DengueAbility d = e != null ? e.GetComponent<DengueAbility>() : null;
            if (d != null)
            {
                d.ConfigureFlight(top - bottom);
                EditorUtility.SetDirty(d);
            }
        }
    }
}

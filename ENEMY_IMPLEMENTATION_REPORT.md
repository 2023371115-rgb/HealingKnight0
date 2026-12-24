# Reporte de implementación de enemigos — respiratorio, nervioso y circulatorio

24 de diciembre de 2026 · 4 minijefes + 14 élites, con figuras provisionales (el arte final se pone sin tocar la lógica).

> **Qué se probó y qué no (léelo primero).**
> - **Compilado aquí:** las 7 asambleas del proyecto compilan sin errores con Roslyn y las DLL de Unity 6000.6.3f1
>   (sin los analizadores de Unity). Ninguna advertencia nueva en los archivos de este trabajo.
> - **Ejecutado aquí:** las **23 pruebas de reglas puras** (`BodyEnemyRulesTests`) corrieron con .NET 8 y el NUnit de
>   Unity, fuera del motor: **23 pasaron, 0 fallaron**.
> - **Compilado pero NO ejecutado:** las **12 pruebas de integración** (`BodyEnemyIntegrationTests`, entran a modo juego).
>   Necesitan Unity: córrelas en *Window → General → Test Runner → EditMode*.
> - **No probado:** la partida real (sensación, balance, colisiones con el escenario), las escenas regeneradas, los
>   prefabs generados, el HUD en pantalla y el dengue dentro del vuelo. Eso solo se puede ver en Unity.

---

## 1. Cómo verlo en Unity

1. Haz *Pull* en GitHub Desktop.
2. **Borra** estas 12 escenas (el armador solo crea lo que falta):
   `Assets/_Project/Scenes/Levels/Respiratorio/` → `Respiratorio_Nariz`, `Respiratorio_Traquea`, `Respiratorio_Pulmones`, `Respiratorio_Amigdalas`;
   `Assets/_Project/Scenes/Levels/Nervioso/` → `Nervioso_Medula`, `Nervioso_Cerebro`, `Nervioso_Hipocampo`, `Nervioso_Ojo`;
   `Assets/_Project/Scenes/Levels/Circulatorio/` → `Circulatorio_Bazo`, `Circulatorio_ArteriasVenas`, `Circulatorio_Corazon`, `Circulatorio_Rinon`.
3. Menú **Healing Knight → Crear proyecto base**. Crea los datos, los 18 perfiles, el asset de interacciones, los
   prefabs y las 12 escenas con los encuentros ya colocados.
4. Corre las pruebas (Test Runner → EditMode). La de prefabs (`LosDieciochoPrefabs_...`) se salta sola si todavía no
   corriste el paso 3.

---

## 2. Arquitectura (qué se reutilizó y qué se agregó)

**Se reutilizó lo que ya existía:**
- `EliteEnemy` (sello, aviso de NODO, música de élite, premio y guardado) y `MiniBossBase` (arena, presentación, reinicio
  al morir, barra del jefe, premio).
- `EnemyHealth` (vida, `DamageScale`, `HealthFloor01`, eventos), `EnemyData` + `EffectivenessTable` (el daño de cada
  medicamento sigue saliendo de ahí), `EnemyBrain` (la IA de siempre cuando la habilidad no tiene el control),
  `Hurtbox`, `CodeSprites`, `ParticleFX`, `Sfx`, `PushWave`, `WalkableArea`, `Heartbeat`, `WaterCurrent`,
  `MotorParalysis`, `PlayerController.Paralyze/ApplySlow`, `PlayerHealth.HealScale`, `FlightBlockers`.
- Los prefabs de los élites son copias de los prefabs de sus patógenos comunes (dibujo, física, IA, hurtbox).

**Se agregó (carpeta `Assets/_Project/Scripts/Gameplay/Enemies/Body/`):**

| Pieza | Para qué |
|---|---|
| `Rules/*` (12 archivos, C# puro, sin Unity) | La lógica comprobable: `IrritationMeter`, `ArmorPool`, `FusionPool`, `ToxinTrack`, `DermatomeRules`, `CardiacRhythmRules`, `MembraneGrowth`, `AfflictionTimers`, `TreatmentCourse` + `AbandonWatch`, `CysticercusRules`, `HostHopRules`, `AttackScheduler`. |
| `EnemyProfile` (ScriptableObject) | Por enemigo: id, nombre, tipo, sistema, nivel, su `EnemyData` (vida, velocidad, debilidades), estados, ataques (daño, enfriamiento, aviso, cantidad), **cómo reacciona a cada medicamento**, debilidades y resistencias (texto), premio, dibujo opcional (sprites que reemplazan las figuras) y **dificultad** (`EnemyTuning`: daño, velocidad, frecuencia, aviso, duración de efectos, recuperación, resistencia, proyectiles, invocaciones). |
| `EnemyInteractionSettings` (ScriptableObject en `Resources/EnemyInteractions`) | Las 6 interacciones, cada una con activar/desactivar, radio, fuerza y **tope de entidades**. |
| `EliteAbility` + `EliteEnemy.Modules.cs` | Cada élite nuevo es un componente propio; `EliteEnemy` le pasa el control (en vez de crecer su `switch`). |
| `ProfiledMiniBoss` + `IBossMeter` | Base de los minijefes con perfil y la **segunda barra** de la barra del jefe (o reemplazo de la vida: el mastocito). |
| Efectos reutilizables | `PathogenShot` (proyectil), `RadialWave` (onda), `HazardCloud` (nube o mancha), `DestructibleStructure` (placa, nódulo, ancla, célula...), `Telegraph` (avisos), `StatusMeters` (indicadores), `PlayerPush` (empujón sin daño), `FakePickup` (corazón falso), `ScreenVeil` (vista roja), `TreatmentPickup` (antitoxina, lágrimas, suero oral), `PlayerAfflictions` (HUD oculto, controles invertidos, recuperación reducida, toxina: todo con duración y fuente). |

**Medicamentos — no hay un segundo sistema.** El daño sigue saliendo de `EnemyData.weaknesses` + `EffectivenessTable`.
El perfil solo agrega efectos que **no son daño** (`MedicationResponse`): `DisableEffects`, `ReduceSpread`, `ModifyState`,
`BlockAbility`, `Interrupt`, `CompleteTreatment`, `Contraindicated`... apuntando a los mismos `MedicationData` del juego.
Las intervenciones que no son cápsulas (antitoxina, lágrimas artificiales, suero oral) son recogibles como el
diurético y el antiácido. Todos los textos aclaran que son simplificaciones del juego, no consejo médico.

**Estados:** cada enemigo es una máquina de estados explícita (`StateName` la expone para depurar y para las pruebas).

**UI provisional (solo cuando importa):** barras sobre el enemigo con un color por tipo (armadura, irritación, fusión,
toxina, tratamiento, urgencia...), íconos con letra (latente `Zz`, bloqueado, vulnerable `!`, avisos ocultos `?`...),
avisos de ataque (círculos, líneas, columnas, marcas) y, en los minijefes, la segunda barra en la barra del jefe.

**Nada huérfano:** todo lo que crea un enemigo se registra (`Own`) y se destruye al morir o desactivarse; los efectos
sobre Knight se quitan por fuente al morir el enemigo y todos al reaparecer; todo lo que se acumula tiene tope.

**Arte:** cada enemigo dibuja figuras provisionales; si en su perfil asignas `bodySprite`, `shieldSprite`,
`projectileSprite` o `structureSprite`, se usan esos dibujos sin tocar la lógica.

---

## 3. Los 18 enemigos

Prefabs: élites en `Assets/_Project/Prefabs/Enemies/Elites/`, minijefes en `Assets/_Project/Prefabs/Bosses/Minijefes/`,
perfiles en `Assets/_Project/Data/Enemies/Perfiles/`. Estado común a todos: **implementado y compilado; probado en sus
reglas fuera de Unity donde aplica; falta probarlo jugando en Unity.**

### Respiratorio

| | R-01 Mastocito desbocado (minijefe · Nariz) |
|---|---|
| Prefab | `Minijefe_Mastocito` · `MastocitoBoss` · perfil `Perfil_R01_Mastocito` |
| Mecánicas | Barra de **IRRITACIÓN** propia (reemplaza a la vida en la barra del jefe). La suben el polen que lo toca (el suyo y el polen común del nivel) y los golpes; la bajan quitar polen (dispararle o tocarlo para aspirarlo) y el tiempo sin estímulos. Umbrales 40/70/90 → descarga de histamina; arriba de 90 **crisis alérgica** (ataca más seguido). **No recibe daño convencional**: al llegar a 0 queda **CALMADO** y termina el encuentro ("¡MASTOCITO CALMADO!"). Ataques: estornudo explosivo, nube de histamina, descarga de gránulos, oleada de polen. |
| Medicamentos | Antihistamínico: bloquea sus efectos 6 s (sin descargas ni nubes; baja el doble de rápido). |
| Pruebas | Reglas: 4 (ejecutadas, pasan). Integración: `Mastocito_SeCalmaSinMorirPorDanio` (no ejecutada). |
| Pendiente | Ajustar el ritmo de la irritación jugando. |

| | R-02 S. aureus con coagulasa (élite · Nariz) |
|---|---|
| Prefab | `Elite_SAureusCoagulasa` · `CoagulaseAbility` |
| Mecánicas | **Cubierta de fibrina** con su barra (`ArmorPool`): absorbe el daño, las **bombas** la rompen (×4), se **regenera si no la interrumpes**. Ataques: embestida encapsulada, coágulo rodante (se rompe a disparos), fragmentación de fibrina (al romperse), refugio defensivo (se rehace rápido y levanta muros; se interrumpe con bomba o 3 golpes). Interacción: cubre de fibrina a los S. aureus comunes cercanos (mitad de daño, tope 3). |
| Medicamentos | Antibiótico (daño de verdad con la cubierta rota). |
| Pruebas | Reglas de armadura: 3 (pasan). |

| | R-03 Difteria (minijefe · Tráquea) |
|---|---|
| Prefab | `Minijefe_Difteria` · `DifteriaBoss` |
| Mecánicas | **Focos de membrana** destructibles en piso, techo y paredes. La membrana crece con ellos (`MembraneGrowth`): las paredes se cierran (achica de verdad el espacio caminable) y el techo baja. Al romper focos **retrocede y el escenario recupera espacio**. Fases: Colonización, Obstrucción, Crisis (3 fases). Toxina: te frena y te traba una habilidad. Con 3 focos o más recibe la mitad de daño. Segunda barra: MEMBRANA. |
| Medicamentos | Antibiótico. **Antitoxina** (recogible aparte, sale en fases 2-3): neutraliza la toxina que circula y te protege un rato; no mata a la bacteria. |
| Pruebas | Reglas: 1 (pasa). Integración: `Difteria_LaMembranaCreceYSeRompe` (no ejecutada). |

| | R-04 Influenza con neuraminidasa (élite · Tráquea) |
|---|---|
| Prefab | `Elite_InfluenzaNeuraminidasa` · `NeuraminidaseAbility` |
| Mecánicas | Infecta **células de la pared** (destructibles) que a los 5 s **liberan viriones** (gemación, tope 5 vivos). Cambia de patrón de movimiento tras cada infección (picada, zigzag, órbita). Ataques: gemación, lluvia de viriones, abanico, mutación superficial (recibe 70% del daño un rato). |
| Medicamentos | Antiviral = oseltamivir: **reduce la liberación** (intervalo ×2.5 y casi todos quedan pegados a la célula). No sella la célula. |
| Pruebas | Integración (huérfanos): `AlMorir_NoQuedanEstructurasHuerfanas` (no ejecutada). |

| | R-05 VSR (minijefe · Pulmones) |
|---|---|
| Prefab | `Minijefe_VSR` · `VsrBoss` + `SyncytialUnit` |
| Mecánicas | Células infectadas sueltas que se buscan; si se tocan 1.4 s se **fusionan** (`FusionPool`): **vida compartida** y ataques según el tamaño (2: golpe de masa y embestida; 3+: onda de choque). Con 35% de daño desde que se fusionó se **fragmenta** (y suelta viriones). Fases: individuos → fusión de 2 → fusión múltiple. Golpes y bombas las separan. Segunda barra: FUSIÓN. Interacción opcional: absorber virus comunes cercanos (apagada por omisión). |
| Medicamentos | Antiviral: **frena la propagación** (esa célula deja de buscar fusión 5 s); daño parcial. NODO aclara que en la vida real casi siempre se trata con soporte. |
| Pruebas | Reglas: 2 (pasan). Integración: `Vsr_SeFusionaYSeFragmenta` (no ejecutada). |

| | R-06 Neumococo encapsulado (élite · Pulmones) |
|---|---|
| Prefab | `Elite_NeumococoEncapsulado` · `CapsuleAbility` |
| Mecánicas | **Cápsula con estado propio** (intacta, agrietada, rota, rehaciéndose) y su barra. Guardia **frontal** (abierta por detrás) o **lateral** (abierta por arriba), cambia cada 5 s: por el lado protegido entra 10% del daño. Bombas la destruyen (×5); sin cápsula recibe ×1.3. Ataques: embestida, deslizamiento, fragmentos de cápsula. |
| Medicamentos | Antibiótico. |

| | R-07 Tuberculosis del granuloma (élite · Pulmones) |
|---|---|
| Prefab | `Elite_TuberculosisGranuloma` · `GranulomaAbility` |
| Mecánicas | **Latente** dentro del granuloma (todo rebota) con **nódulos sólidos** que bloquean el paso; romperlos abre el granuloma (si tardas, se reactiva sola). Activa: nódulo infeccioso, expansión granulomatosa, descarga bacteriana; tras un rato o 25% de daño se vuelve a encerrar (puede refugiarse en uno de sus nódulos). **Tratamiento completo**: 5 dosis de antibiótico separadas ≥1.2 s; mientras falte, no baja de 30%. Las dosis **no se pierden** por esperar (no hay resistencia automática). Si abandonas el encuentro, regresa a la latencia. |
| Medicamentos | Antibiótico = dosis del tratamiento. |
| Pruebas | Reglas: 2 (pasan). |

| | R-08 S. pyogenes imitador (élite · Amígdalas) |
|---|---|
| Prefab | `Elite_SPyogenesImitador` · `MimicAbility` |
| Mecánicas | **Disfrazado de corazón de vida** (sin destellos, late a destiempo, parpadea morado). Al tocarlo muerde; al dispararle se descubre. Se vuelve a disfrazar si estás lejos. **Colonias**: corazones falsos que revientan en fiebre (tope 3). Ataques: onda de fiebre, infección faríngea, proyectiles en cadena. Junto hay un corazón **de verdad** para comparar. |
| Medicamentos | Antibiótico. NODO: tratamiento completo y fiebre reumática. |

### Nervioso

| | N-01 Cisticerco (minijefe · Cerebro) |
|---|---|
| Prefab | `Minijefe_Cisticerco` · `CisticercoBoss` |
| Mecánicas | Fase 1 **quiste** (la membrana se lleva el daño). Fase 2 **reacción inflamatoria**: ondas inflamatorias, descargas eléctricas, convulsión. Fase 3 **combinada**: + ganchos del escólex, más rápido. Medidor de inflamación (`CysticercusRules`). Segunda barra: QUISTE y luego INFLAMACIÓN. Ataques: presión intracraneal, descarga eléctrica, convulsión, onda inflamatoria. |
| Medicamentos | **Tres efectos distintos**: antiparasitario (daña; al morir la larva sube la inflamación), antiinflamatorio (baja la inflamación y debilita las ondas; no daña), anticonvulsivo (bloquea convulsiones y descargas 7 s; no daña). |
| Pruebas | Reglas: 2 (pasan). Integración: `Cisticerco_PasaPorSusTresFases` (no ejecutada). |

| | N-02 Tétanos (élite · Médula) |
|---|---|
| Prefab | `Elite_Tetanos` · `TetanusAbility` |
| Mecánicas | Vive en la **herida**; tres **fibras** (piso y dos plataformas). La toxina **viaja por la fibra** hasta el SNC (`ToxinTrack`); la fibra parpadea naranja. Si llega y sigues en esa fibra: **rigidez** (`Paralyze`). Ataques: bloqueo muscular, espasmo (todas menos la verde), contracción involuntaria, salto entre fibras. |
| Medicamentos | Antibiótico. **Antitoxina** (recogible cada 15 s): neutraliza los pulsos en camino. |
| Pruebas | Reglas: 2 (pasan). Integración: `Tetanos_LaToxinaRecorreLasFibras` (no ejecutada). |

| | N-03 Varicela-zóster (élite · Médula) |
|---|---|
| Prefab | `Elite_VaricelaZoster` · `ZosterAbility` |
| Mecánicas | Duerme en un **ganglio** (todo rebota) y se reactiva en **un solo lado** (`DermatomeRules`): la franja de vesículas **nunca cruza la mitad**. Ataques: brote de ampollas, explosión de vesículas, dolor neuropático, reactivación. |
| Medicamentos | Antiviral: daña, acorta el brote y deja menos ampollas en el siguiente. |
| Pruebas | Reglas: 1 (50 rondas; pasa). |

| | N-04 Meningococo de la púrpura (élite · Cerebro) |
|---|---|
| Prefab | `Elite_MeningococoPurpura` · `PurpuraAbility` |
| Mecánicas | Sus embestidas dejan **manchas que crecen** y dañan (tope 8). Barra de **urgencia**: a los 22 s llama refuerzos (tope 3) y 10 s después crea zonas de **colapso circulatorio**. Ataques: púrpura, lluvia bacteriana, refuerzos, expansión de lesiones. |
| Medicamentos | Antibiótico (rápido). NODO: la prueba del vaso NO descarta la enfermedad. |

| | N-05 Herpes de la memoria (élite · Hipocampo) |
|---|---|
| Prefab | `Elite_HerpesMemoria` · `MemoryHerpesAbility` |
| Mecánicas | **HUD oculto**, **falsos objetos de curación**, **controles invertidos** (2.5 s), **avisos ocultos** (pero suenan), **eco neural** (repite disparos donde los hizo). Todo con aviso y duración (`PlayerAfflictions`); se restaura solo, al darle con antiviral y al morir. |
| Medicamentos | Antiviral: daña y restaura al momento. |
| Pruebas | Reglas: 2 (pasan). Integración: `Herpes_LasAlteracionesDelHudSeRestauran` (no ejecutada). |

| | N-06 Adenovirus del ojo rojo (élite · Ojo) |
|---|---|
| Prefab | `Elite_AdenovirusOjoRojo` · `RedEyeAbility` |
| Mecánicas | La pantalla se **enrojece por partes** (`ScreenVeil`) y sus disparos la irritan más. **Reflejos falsos** de Knight y **copias falsas** de sí mismo (revientan con un disparo, sus disparos no dañan). Lluvia de lágrimas. Con la vista limpia recibe ×1.5. |
| Medicamentos | **Lágrimas artificiales** (recogible cada 12 s): limpian la vista 8 s, **no curan**. Antiviral como simplificación (NODO lo aclara). |

### Circulatorio

| | C-01 Leishmania (élite · Bazo) |
|---|---|
| Prefab | `Elite_Leishmania` · `LeishmaniaAbility` + `AllyMacrophage` (prefab `Macrofago_Aliado`) |
| Mecánicas | Se esconde **dentro de macrófagos aliados** (invisible e invulnerable) y dispara desde ahí; **escape celular** con aviso (el macrófago se abulta); afuera es vulnerable ~5.5 s y luego **infecta a otro** (`HostHopRules`); los que deja quedan infectados un rato (algunos con indicador sutil). Los sanos dejan pasar tus disparos; a los infectados sí les pegas (es tu aliado). **La Leishmania nunca daña a su huésped.** |
| Medicamentos | Antiparasitario (afuera). |
| Pruebas | Reglas: 1 (pasa). Integración: `Leishmania_NoDaniaAlMacrofagoAliado` (no ejecutada). |

| | C-02 Dengue (élite · Arterias y venas) |
|---|---|
| Prefab | `Elite_Dengue` · `DengueAbility` |
| Mecánicas | Cerca de él te **recuperas menos**. **Fugas vasculares** en la pared que gotean plasma (zonas persistentes, tope 6). Lluvia hemorrágica. **Falsa recuperación** → **fase crítica**. Como Arterias y venas es de **vuelo**, se coloca en modo vuelo: **detiene la pantalla** mientras vive (como el ateroma) y el plasma flota cerca de la pared. |
| Medicamentos | **Antiinflamatorio CONTRAINDICADO** (perfil): no daña, lo cura un poco, abre una fuga, te baja la recuperación y sale "¡CONTRAINDICADO!" con el motivo. Lo demás, daño parcial. **Suero oral** (recogible): recuperación normal y seca fugas cercanas. |
| Pruebas | Integración: `Dengue_ReconoceLosMedicamentosContraindicados` (no ejecutada). |

| | C-03 Coxsackie (élite · Corazón) |
|---|---|
| Prefab | `Elite_Coxsackie` · `CoxsackieAbility` + `BeatLiftPlatform` (prefab `Plataforma_MusculoCardiaco`) |
| Mecánicas | Alterna **ritmo estable** (recibe ×1.5) con arritmias avisadas: **latido prematuro, latido débil** (las plataformas casi no suben), **taquicardia, fibrilación** (`CardiacRhythmRules` → `Heartbeat`). Dispara al ritmo de los latidos alterados. **Al neutralizarlo se restauran los valores originales del latido.** |
| Medicamentos | Antiviral como simplificación. |
| Pruebas | Reglas: 2 (pasan). Integración: `Coxsackie_RestauraElRitmoNormal` (no ejecutada). |

| | C-04 E. coli de las fimbrias (élite · Riñón) |
|---|---|
| Prefab | `Elite_EColiFimbrias` · `FimbriaeAbility` |
| Mecánicas | **Anclada** con fimbrias (anclas destructibles): la corriente no la mueve y recibe 60%. **Suelta**: la corriente la arrastra (si la estrella contra la pared se daña) y recibe ×1.5, hasta que se vuelve a pegar. Ataques: arrastre por fimbrias (gancho que se rompe a disparos), colonización (biopelícula), adhesión múltiple, expansión de biopelícula (suelta una E. coli, tope 2). |
| Medicamentos | Antibiótico. NODO: el agua ayuda, pero no cura una infección bacteriana. |
| Pruebas | Integración: `EColi_LasFimbriasSeRompen` (no ejecutada). |

---

## 4. Interacciones (`Resources/EnemyInteractions.asset`, editables)

| Interacción | Qué hace | Tope |
|---|---|---|
| Mastocito + polen | El polen que llega (el suyo y el polen común cercano) sube la irritación | 10 granos |
| S. aureus + fibrina | Muros de fibrina en su refugio y cubierta para los S. aureus comunes cercanos | 3 cubiertos, 2 muros |
| VSR + compatibles | Fusión de sus células; opcional: virus comunes cercanos (`includeCommonEnemies`, apagado) | 4 por grupo |
| TB + granuloma | Se refugia en uno de sus nódulos | 4 nódulos vivos |
| Leishmania + macrófagos | Usa los macrófagos del nivel (o trae los suyos) | 4 |
| Dengue + escenario vascular | Fugas en la pared y charcos de plasma | 3 fugas, 6 charcos |

---

## 5. Dónde quedó cada uno (instrucciones de colocación)

Cada nivel se **alarga** abriendo un tramo nuevo antes de su sección final (que se recorre a la derecha); así no se
enciman con lo que ya había. Constantes en `SceneSetup.BodyEnemies.cs` (`NarizExtra`, etc.).

| Nivel | Tramo nuevo | Contenido |
|---|---|---|
| Nariz (+64) | 201–265 | S. aureus con coagulasa (x≈214) con dos S. aureus comunes · arena del Mastocito 232–262 · la arena final pasa de 203 a 267 |
| Tráquea (+66) | 179–245 | Influenza con neuraminidasa (x≈193, en el aire) · arena de la Difteria 211–241 · la Reina pasa de 185 a 251 |
| Pulmones (+90) | 185–275 | Neumococo encapsulado (x≈197) · TB del granuloma (x≈219) · arena del VSR 235–267 · la salida se recorre |
| Amígdalas (+28) | 150–178 | S. pyogenes imitador (x≈165) y un corazón de verdad (x≈156) · el Absceso pasa de 156 a 184 |
| Cerebro (+62) | 198.6–260.6 | Meningococo de la púrpura (x≈212) · arena del Cisticerco 228–258 · la Corteza pasa de 202 a 264 |
| Médula | dos estaciones | Tétanos con sus fibras ≈1097–1131 (después del tramo 2) · Zóster ≈1703–1735 (después del tramo 3) |
| Hipocampo (+26) | 163–189 | Herpes de la memoria (x≈177) · la arena de la Rabia pasa de 171 a 197 |
| Ojo (+26) | 168–194 | Adenovirus (x≈182), después del punto ciego · el Toxoplasma pasa de 175 a 201 |
| Bazo (+30) | 189–219 | Leishmania (x≈204) y 4 macrófagos aliados · Epstein-Barr pasa de 194 a 224 |
| Arterias y venas | x=1172 (vuelo) | Dengue después del ateroma; detiene la pantalla |
| Corazón (+34) | 176.5–210.5 | Coxsackie (x≈194) y 4 plataformas de músculo cardiaco · T. cruzi pasa de 184 a 218 |
| Riñón (+32) | 342–374 | E. coli de las fimbrias (x≈356) con una corriente que va y viene · el Cálculo pasa de 346 a 378 |

Para ponerlos a mano en otra escena: arrastra el prefab, y en su `EliteEnemy` llama/ajusta **piso y zona** (`Place`)
o, en los minijefes, `arenaFrom`, `arenaTo` y `floorY`. El dengue en un nivel de vuelo necesita `ConfigureFlight`.
Los medicamentos del nivel se calculan solos (los perfiles dicen cuáles sirven; los contraindicados no cuentan).

---

## 6. Pruebas

**Ejecutadas aquí (fuera de Unity, .NET 8 + NUnit de Unity): 23/23 pasan** — `Assets/_Project/Tests/EditMode/BodyEnemyRulesTests.cs`:
calmar sin vida, polen que impide calmarse, umbrales y bloqueo, alivio y bajada doble; armadura (absorbe, bombas,
regeneración, interrupción, reconstrucción); membrana que crece y retrocede; fusión, tope y fragmentación; toxina que
viaja y llega, cambio de fibra y antitoxina; dermatoma que nunca cruza (50 rondas); ritmo que alterna, avisa y se
restaura; latido débil; efectos de HUD que se quitan solos, por fuente y todos; tratamiento completo sin pérdida por
esperar; abandono; fases y medicamentos del cisticerco; elección de huésped; selector de ataques.

**Compiladas, no ejecutadas (necesitan Unity): 12** — `BodyEnemyIntegrationTests.cs`: las 10 verificaciones pedidas
(mastocito, difteria, VSR, cisticerco, tétanos, herpes, Leishmania, dengue, Coxsackie, E. coli) + nada huérfano + los
18 prefabs con sus componentes. Ninguna escribe en tu partida guardada (el premio se apaga en las pruebas).

---

## 7. Pendientes

- **Probar jugando** cada encuentro y ajustar vida, daño y tiempos en sus perfiles (todo está en el inspector).
- **Arte final**: sprites en los perfiles (`visual.*`) y retratos del bestiario (las 10 fichas nuevas no tienen dibujo).
- Revisar que los tramos nuevos se vean bien con el fondo de cada nivel y que la altura del techo de la Difteria (7.2)
  coincida con el techo real de la Tráquea.
- El **dengue en vuelo** es el caso más distinto: revisar que la pantalla se detenga en el lugar correcto.
- Sonidos propios (hoy usan efectos que ya existían).
- La "Sala de jefes" no se tocó: los minijefes nuevos no aparecen ahí.

---

## 8. Archivos

**Nuevos (Gameplay):** `Enemies/Body/Rules/` (12 archivos), `Enemies/Body/Shared/` (`EnemyProfile`,
`EnemyInteractionSettings`, `EliteAbility`, `EliteEnemy.Modules`, `ProfiledMiniBoss`, `StatusMeters`, `Telegraph`,
`PathogenShot`, `RadialWave`, `HazardCloud`, `DestructibleStructure`, `PlayerPush`, `FakePickup`, `RewardHeartSpot`),
`Enemies/Body/Respiratory/` (`MastocitoBoss`, `PollenGrain`, `CoagulaseAbility`, `FibrinCoat`, `DifteriaBoss`,
`NeuraminidaseAbility`, `VsrBoss`, `SyncytialUnit`, `CapsuleAbility`, `GranulomaAbility`, `MimicAbility`),
`Enemies/Body/Nervous/` (`CisticercoBoss`, `TetanusAbility`, `ZosterAbility`, `PurpuraAbility`, `MemoryHerpesAbility`,
`RedEyeAbility`), `Enemies/Body/Circulatory/` (`AllyMacrophage`, `LeishmaniaAbility`, `DengueAbility`,
`BeatLiftPlatform`, `CoxsackieAbility`, `FimbriaeAbility`), `Player/PlayerAfflictions`, `Level/TreatmentPickup`,
`Effects/ScreenVeil`.

**Nuevos (Editor):** `DataSetup.BodyEnemies.cs`, `PrefabSetup.BodyEnemies.cs`, `SceneSetup.BodyEnemies.cs`.
**Nuevos (Pruebas):** `BodyEnemyRulesTests.cs`, `BodyEnemyIntegrationTests.cs`.

**Modificados (cambios pequeños y compatibles):**
- `EliteEnemy.cs` — 14 valores nuevos al final de `EliteKind`; presentación separada en `Announce()`; si un módulo la
  retiene, espera a que se revele.
- `EliteEnemy.Abilities.cs` — pasa el control al módulo (si hay).
- `MiniBossBase.cs` — fase, letrero de fase, letrero y mensaje final se pueden cambiar (los minijefes de antes quedan
  igual); bandera para que las pruebas no den premio.
- `BossBar.cs` — segunda barra opcional (`IBossMeter`) y medidor que reemplaza la vida.
- `HUD.cs` — el panel del jugador se desvanece mientras dure "HUD oculto".
- `PlayerInputReader.cs` — controles invertidos mientras dure ese efecto.
- `PlayerController.cs` — al reaparecer se quitan todos los efectos.
- `Heartbeat.cs` — `Strength` (fuerza del latido), `LiftNow` y `TriggerEarlyBeat`.
- `WaterCurrent.cs` — lista de corrientes y `FlowAt`.
- `DataSetup.cs`, `PrefabSetup.cs`, `SceneSetup.cs` — clases `partial`, llamadas a lo nuevo, niveles alargados, y los
  medicamentos del nivel ahora incluyen los de los perfiles.

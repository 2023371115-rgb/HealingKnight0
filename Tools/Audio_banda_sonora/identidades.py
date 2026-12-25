"""
IDENTIDADES de los mundos de Healing Knight: qué hace que cada canción sea la suya, en una sola tabla.

Están todas las canciones: los cuatro pilotos aprobados (para comparar), las 22 de los niveles, sistemas y el final, y las 16 de los
jefes de cada nivel (escritas en jefes.py). Los instrumentos son los que suenan de verdad en
cada canción, no los que se planearon.

    python identidades.py             la tabla y las parejas que más se parecen
    python identidades.py --tabla     la tabla en Markdown
El BPM y la tónica son los que ya tiene cada nivel en el juego.
"""
import argparse
from dataclasses import dataclass
from itertools import combinations

import jefes

PILOTO, COMPUESTA = "piloto aprobado", "compuesta"


@dataclass(frozen=True)
class Identidad:
    sistema: str
    mundo: str
    lugar: str
    estado: str
    bpm: float
    tonica: str
    modo: str
    compas: str                   # el paso: cómo se cuenta
    ritmo: str                    # su ritmo característico
    protagonistas: tuple
    secundarios: tuple
    percusion: tuple
    ambiente: tuple
    evolucion: str
    distinto: str                 # qué lo separa de su piloto y de sus hermanos
    paso: str = ""                # familia rítmica, para comparar


IDENTIDADES = {
    # ------------------------------------------------------------------ DIGESTIVO: percusión orgánica y metal, ritmos físicos, ácido
    "Digestivo_Estomago": Identidad(
        "Digestivo", "Estómago", "La cámara corrosiva", PILOTO, 128, "Re", "menor", "4/4", "la contracción: golpes cada vez más juntos, 5-4-3-2-2", ("ácido", "órgano de tubos", "yunque"),
        ("dron de hierro", "rugido"), ("tambor hueco", "chatarra", "tubos", "cadena"), ("gruñidos y burbujas", "metal que cruje"), "aprieta y suelta, y las secciones se acortan hasta el clímax", "", "contracción"),
    "Digestivo_Boca": Identidad(
        "Digestivo", "Boca", "La fortaleza de los colmillos", COMPUESTA, 124, "La", "dórico", "4/4 con swing", "la mordida: dos golpes, hueco, dos golpes, hueco, ¡crac!", ("xilófono de dientes", "clavecín", "silbido"),
        ("arpa de boca", "cuerdas pellizcadas", "organillo", "bajo de hilo tenso"), ("quijada", "colmillos", "portón", "rejas", "engranajes"), ("corrientes entre los colmillos", "cadenas y trampas en otras salas"),
        "se baja el puente, se esquivan muelas y trampas, se corre, se apaga la luz y las dos mandíbulas chocan",
        "seca y juguetona donde el Estómago es espeso; el ácido, que allí lleva el tema, aquí es solo la saliva que contesta al pelear", "swing"),
    "Digestivo_IntestinoDelgado": Identidad(
        "Digestivo", "Intestino delgado", "El bosque encantado", COMPUESTA, 126, "Mi", "dórico", "12/8", "la barcarola: tres paladas que se mecen, y la corriente cambia de apoyo (3+3+2+2+2)", ("ocarina", "marimba", "zampoña"),
        ("kalimba", "arpa", "tambor de lengüetas", "flauta", "voz de la tenia"), ("tronco", "tambores de mano", "semillas", "palos", "cañas"), ("río", "hojas y grillos", "pájaros que no existen", "la balsa que cruje"),
        "la balsa sale, el río acelera, un claro lo detiene, la tenia aparece, se la persigue y se escapa dos veces",
        "es la única en 12/8 y la única luminosa del sistema: madera, caña y agua donde el Estómago tiene hierro; el ácido vive dentro de la tenia", "12/8"),
    "Digestivo_IntestinoGrueso": Identidad(
        "Digestivo", "Intestino grueso", "Las cavernas de la serpiente", COMPUESTA, 130, "Do", "frigio con la quinta rebajada", "4/4 a la mitad (se siente a 65)", "pasos en el barro: compases partidos en 5+5+6 o en 7+9", ("serpentón", "litófono", "voz de la tenia"),
        ("tubo de barro soplado", "ácido", "colchón de caverna", "órgano de tubos lejano"), ("tambor de cueva", "rocas", "barro", "cascarones", "gong"), ("aire de cueva y goteras", "el cuerpo que se arrastra", "crías en los nidos", "agua que sube"),
        "se entra, se sigue un rastro, se cruzan los nidos, el agua sube compás a compás, todo se hunde y la serpiente sale",
        "la más lenta y pesada; la melodía va en el registro grave y se oye también bajo el agua, y la tenia que huía en el bosque aquí está en su casa", "medio tiempo"),
    # ------------------------------------------------------------------ RESPIRATORIO: viento, metales y electrónica
    "Respiratorio_Traquea": Identidad(
        "Respiratorio", "Tráquea", "La marcha del aire", PILOTO, 138, "Sol", "dórico", "4/4", "inhala dos compases, exhala dos: bombo de trance que respira", ("trombón", "clarinete", "trompeta"),
        ("flauta", "tuba", "arpegio trance"), ("bombo", "bocanadas de aire", "válvulas"), ("respiración", "viento en el tubo"), "marcha, apnea y a pleno pulmón", "", "bombo recto"),
    "Respiratorio_Nariz": Identidad(
        "Respiratorio", "Nariz", "El paso de la ventisca", COMPUESTA, 136, "Re", "lidio", "4/4 que tropieza", "habanera resbalosa (3+1+2+2) con hipos: se carga, se corta y estornuda donde no toca", ("trompeta con sordina de émbolo", "clarinete que resbala", "trombón baboso"),
        ("fagot", "flautín", "cuerdas que tiritan", "carámbanos", "bajo de moco (sintetizador que se estira)", "tuba"), ("palmadas húmedas", "caja china", "gotas espesas"), ("ventisca", "copos y nieve pisada"), "cada sección carga un estornudo: sube, se calla, estalla y la canción aparece en otro sitio",
        "es cómica y viscosa: nada de marcha ni de épica; los silencios forman parte del ritmo", "habanera"),
    "Respiratorio_Pulmones": Identidad(
        "Respiratorio", "Pulmones", "El archipiélago de las nubes", COMPUESTA, 138, "La", "mixolidio", "4/4 en olas de dos compases", "vaivén ancho: una corriente sube durante un compás y baja en el siguiente", ("trompas", "flauta en lo alto", "violines"),
        ("clarinetes en arpegio", "contrabajos", "trombones y trompetas en el clímax"), ("timbales", "platos", "tambores amplios"), ("corrientes que cruzan", "velas y jarcias"), "de isla en isla, cada una más alta; en el clímax el barco volador contesta con los trombones",
        "la más abierta: notas largas y cuartas donde la Tráquea va paso a paso; casi sin bombo de trance", "olas"),
    "Respiratorio_Amigdalas": Identidad(
        "Respiratorio", "Amígdalas", "La orden de los caballeros", COMPUESTA, 136, "La", "dórico", "4/4 de marcha", "paso de revista con tresillo de corneta, que en el clímax se vuelve galope", ("trompetas en fanfarria", "trombones", "pífano"),
        ("tuba", "coral de trombones", "coro de caballeros", "bajo de sintetizador"), ("caja militar", "timbales", "bombo de marcha", "platos de mano", "yunque del armero"), ("patio de armas", "armaduras"), "una trompeta sola, luego una fila, luego la orden entera, y la carga",
        "la única marcha de verdad del juego: heroica y ordenada, con caja militar", "marcha"),
    # ------------------------------------------------------------------ NERVIOSO: sintetizadores, bajos, guitarras, breaks
    "Nervioso_Medula": Identidad(
        "Nervioso", "Médula espinal", "Sobrecarga neuronal", PILOTO, 172, "Mi", "menor", "4/4", "neurofunk: el riff empuja y el bajo muerde a contratiempo", ("guitarra izquierda", "guitarra derecha", "sintetizador líder"),
        ("bajo neuro", "bajo eléctrico"), ("batería de banda", "break"), ("zumbido eléctrico", "chispas"), "impulso, riff, puente y descarga", "", "break rápido"),
    "Nervioso_Cerebro": Identidad(
        "Nervioso", "Cerebro", "La torre del archimago", COMPUESTA, 174, "Mi", "frigio dominante", "4/4 a la mitad, con arpegios de 7+9", "un arpegio que cuenta: vuelve al Mi y salta cada vez tres semitonos más", ("arpegiador", "órgano mágico", "armónicos de guitarra"),
        ("coro digital", "guitarra distorsionada", "bajo neuro contenido"), ("break a medio tiempo", "runas de piedra"), ("engranajes de la torre", "ecos de otros pisos"), "cuatro lóbulos, cuatro pisos: el Mi se queda y la armonía cambia de piso; arriba suenan los cuatro",
        "cerebral y vertical: manda el arpegio, no el riff; las guitarras solo iluminan", "arpegio"),
    "Nervioso_Hipocampo": Identidad(
        "Nervioso", "Hipocampo", "La biblioteca de los recuerdos", COMPUESTA, 174, "Si bemol", "menor", "4/4", "liquid: un break ligero que nunca se detiene, como el suelo que desaparece", ("caja de música que se desafina", "guitarra al revés", "voz etérea"),
        ("guitarra limpia", "arpegio que cambia cada vuelta", "sub redondo", "piano eléctrico"), ("break ligero", "páginas"), ("cinta gastada", "ecos de otras salas"), "la melodía aparece con huecos y con notas cambiadas; solo al final se recuerda entera",
        "la más etérea y en movimiento constante; el efecto es el recuerdo que se deforma", "break ligero"),
    "Nervioso_Ojo": Identidad(
        "Nervioso", "Ojo", "El palacio del tirano", COMPUESTA, 160, "Fa sostenido", "menor armónico", "4/4 con un poco de swing", "pasos de puntillas y una nota fija que vigila; cada tanto barre la sala", ("guitarra con trémolo", "sintetizador que abre y cierra la pupila", "theremin"),
        ("contrabajo", "voces digitales", "guitarra distorsionada cuando te ven"), ("escobillas", "chasquidos"), ("noche de palacio", "reloj", "el haz que barre", "la alarma"), "infiltrarse, esconderse, ser visto; la mirada pasa cada vez más seguido hasta la alarma",
        "espionaje: mucho silencio y graves discretos donde la Médula lo llena todo", "sigilo"),
    # ------------------------------------------------------------------ CIRCULATORIO: tambores, ritmo tribal, energía
    "Circulatorio_Rinon": Identidad(
        "Circulatorio", "Riñón", "El santuario de filtración", PILOTO, 108, "Si", "dórico", "4/4 contra 3", "canon de campanas: tres contra cuatro", ("campanas de vidrio", "copas frotadas"),
        ("pad de agua", "coro lejano"), ("tambor de agua", "golpes sumergidos"), ("gotas", "corriente"), "se hunde, filtra y vuelve a la superficie", "", "tres contra cuatro"),
    "Circulatorio_Bazo": Identidad(
        "Circulatorio", "Bazo", "El cementerio sagrado", COMPUESTA, 112, "Sol", "pentatónico menor", "ritual de 5 sobre 4/4", "procesión: el tambor cuenta cinco y los pasos cuentan cuatro", ("flauta de hueso", "coro ritual", "campana de bronce"),
        ("canto de garganta", "guembri", "cuerno"), ("tambores rituales", "huesos", "sonajero"), ("viento entre lápidas", "tierra que se mueve", "murmullos"), "procesión, guardia, y un rito que levanta a los muertos: el coro se tuerce y el ritmo empieza a ir al revés",
        "solemne y vocal; ni agua ni vidrio, que son del Riñón", "ritual de cinco"),
    "Circulatorio_Corazon": Identidad(
        "Circulatorio", "Corazón", "La gran forja", COMPUESTA, 136, "Mi", "menor", "4/4 que se rompe en 7+9 y 5+6+5", "el martillo: golpe, golpe, dos abajo y uno que salta; la arritmia se come medio tiempo", ("yunques gigantes afinados", "cuerno de forja", "coro de herreros"),
        ("bajo de fuelle", "armonio de fuelle", "martillitos"), ("tambores taiko", "maquinaria", "martillo pilón", "cadenas"), ("fuego y fuelles", "un latido al fondo", "metal que se enfría"), "todo a tiempo, falla un golpe, la forja se desordena y arranca otra vez",
        "el ritmo es la melodía; el martillo es de forja, grande y con fuego, no el yunque seco del Estómago", "martillo"),
    "Circulatorio_ArteriasVenas": Identidad(
        "Circulatorio", "Arterias y venas", "La persecución del dragón", COMPUESTA, 124, "La", "menor", "4/4 al doble (galope a 248)", "galope de tambores sin descanso, con un aletazo cada compás", ("cuernos de guerra", "cuerdas en ostinato", "coro a pleno pulmón"),
        ("bajo pulsante", "cuerdas raspadas"), ("taikos", "aros", "timbales", "platos"), ("viento a toda velocidad", "aletazos", "rugidos y llamaradas"), "despegar, perseguir, cruzar la tormenta, ver a la bestia y, al fondo, la capital",
        "la más rápida y la más cinematográfica del sistema", "galope"),
    # ------------------------------------------------------------------ PACIENTE 000
    "Final_Paciente000": Identidad(
        "Paciente 000", "Paciente 000", "El castillo del rey demonio", COMPUESTA, 160, "Re", "menor armónico", "4/4 que se divide", "una célula que se parte: un golpe, dos, cuatro, ocho", ("violonchelo del Homúnculo", "órgano del castillo", "coro roto"),
        ("ácido desafinado", "metales al revés", "guitarras que se pudren", "campanas rajadas", "piano de juguete"), ("los tambores de los cuatro sistemas, uno por portal",), ("el castillo", "portales", "ecos de las tierras recorridas"),
        "la célula sola, el trono, un portal por cada tierra recorrida, el recuerdo de dónde nació, y el rey demonio",
        "usa los timbres de los cuatro sistemas ya corrompidos, pero su tema es nuevo", "división"),
    "Final_Fase1": Identidad(
        "Paciente 000", "Homúnculo, fase 1", "Proliferación", COMPUESTA, 132, "Re", "menor armónico", "4/4 de juguete", "salta a la cuerda: una, dos, cuatro, ocho", ("piano de juguete", "violonchelo del Homúnculo"),
        ("caja de música", "órgano del castillo", "bajo de goma"), ("palmas", "bombo", "células que se parten"), ("el castillo", "un latido"), "una célula, dos, cuatro, ocho, demasiadas... y otra vez una",
        "el tema del Homúnculo como lo tocaría un niño: gracioso hasta que hay demasiados", "juguete"),
    "Final_Fase2": Identidad(
        "Paciente 000", "Homúnculo, fase 2", "Mutación", COMPUESTA, 142, "Re", "se tuerce: tonos enteros y tritonos", "4/4 con golpes corridos", "la misma frase con un gen equivocado, y cada sección con otro cuerpo",
        ("ácido", "guitarra podrida", "trompeta burlona"), ("clarinete viscoso", "hilo de fibrina", "bajo rodante"), ("bombo", "taiko", "huesos", "fallos digitales"), ("el castillo", "ecos"),
        "algo cambia, le salen espinas, se burla, se deshace en tonos enteros y se arma distinto", "el tema del Homúnculo con las notas cambiadas de sitio; toma prestado un instrumento de cada tierra", "mutante"),
    "Final_Fase3": Identidad(
        "Paciente 000", "Homúnculo, fase 3", "Angiogénesis", COMPUESTA, 146, "Re", "menor armónico", "4/4 solemne", "vasos que crecen: el bajo baja siempre por el mismo lamento mientras todo se hincha encima",
        ("órgano del castillo", "coro", "violonchelo del Homúnculo"), ("cuerdas", "metales", "hilo de fibrina"), ("tambores grandes", "latido"), ("el castillo", "torrente de sangre"),
        "crece, se corona, tose, llora, vuelve a crecer y lo alimenta todo", "el tema del Homúnculo convertido en himno de rey; es la más grandiosa de las cuatro", "lamento"),
    "Final_Fase4": Identidad(
        "Paciente 000", "Homúnculo, fase 4", "Colapso celular", COMPUESTA, 174, "Re", "de menor a mayor", "4/4", "se cae a pedazos y se levanta: compases rotos hasta que vuelve el pulso", ("violonchelo que se derrite", "trompetas del reino", "guitarra distorsionada"),
        ("coro ritual", "flauta", "yunque", "órgano del castillo"), ("batería de banda", "taiko", "fallos digitales"), ("el castillo que se hunde", "los cuatro orbes"),
        "el suspiro se derrite, alguien recuerda el tema del cuerpo, los cuatro orbes lo tocan juntos y amanece en mayor", "es donde el tema del Homúnculo pierde: el del cuerpo vuelve trozo a trozo y gana", "derrumbe"),
    # ------------------------------------------------------------------ LOS JEFES DE LOS SISTEMAS (sus minijefes usan la misma canción sin la Melodía)
    "Digestivo_Jefe": Identidad(
        "Digestivo", "Jefe del Digestivo", "El hambre", COMPUESTA, 134, "Re", "frigio dominante", "4/4 que mastica", "mastica dos veces lo mismo, da un tirón y traga", ("ácido", "voz de la tenia", "órgano de tubos"),
        ("bajo ácido", "tubo de barro", "dron de hierro", "arpa de boca"), ("tambor hueco", "chatarra", "quijada", "rocas", "cadenas"), ("tripa", "colmillos"), "mastica, se retuerce, traga (la canción se cae por un pozo) y te persigue",
        "junta el hierro del Estómago, los dientes de la Boca, la voz de la tenia y las rocas de la cueva en un solo cuerpo", "masticar"),
    "Respiratorio_Jefe": Identidad(
        "Respiratorio", "Jefe del Respiratorio", "Sin aliento", COMPUESTA, 145, "Fa", "frigio dominante", "4/4 que se ahoga", "bocanada corta, hueco, bocanada más alta; y la tos corta el compás", ("trompeta", "trompa", "trombón"),
        ("bajo que rueda", "coro", "cuerdas cortas", "flautín que silba"), ("bombo", "toses", "caja", "válvulas", "timbales"), ("un pecho enorme", "ahogos"), "ataca, tose, se hincha, se queda sin aire, silba, y vuelve con todo",
        "los metales del sistema con cada vez menos aire: los huecos son parte del ataque", "ahogo"),
    "Nervioso_Jefe": Identidad(
        "Nervioso", "Jefe del Nervioso", "Rabia", COMPUESTA, 176, "Mi", "menor con tritono", "4/4 a toda velocidad", "tres golpes en la misma nota y un salto al tritono", ("guitarra de surf", "guitarra distorsionada", "theremin"),
        ("bajo neuro", "órgano mágico", "caja de música que tiembla"), ("batería de banda", "toms", "mordiscos", "cortocircuitos"), ("fiebre", "zumbido", "dientes que castañean"),
        "la mordida, la espuma, el miedo al agua (todo se queda quieto) y la convulsión", "la más rápida y nerviosa: surf y metal que dispara solo, con un centro de silencio", "ráfaga"),
    "Circulatorio_Jefe": Identidad(
        "Circulatorio", "Jefe del Circulatorio", "La marea roja", COMPUESTA, 140, "Mi", "frigio dominante", "4/4 en 3+3+2", "danza de guerra: tres, tres y dos, con un giro de muñeca al final", ("chirimía", "coro ritual", "herreros"),
        ("guembri", "hilo de fibrina", "campana de bronce", "cuerno"), ("taikos", "palmas", "huesos", "sonajero", "martillo pilón"), ("torrente", "latido"), "sube la fiebre, el enjambre, la piedra, el latido se tuerce y todo choca",
        "reúne a los tambores del sistema en una danza; ninguna otra va en tres, tres y dos", "tres, tres y dos"),
    "Circulatorio_GranTrombo": Identidad(
        "Circulatorio", "Gran Trombo", "El tapón", COMPUESTA, 130, "Re", "menor con la quinta rebajada", "4/4 que se atasca", "se va pegando: una nota, luego dos, luego tres; y los huecos del compás se van tapando", ("trombo (metal de sintetizador)", "cuerno", "yunque gigante"),
        ("hilo de fibrina", "bajo rodante", "cuerdas cortas", "coro ritual"), ("bombo", "caja", "taikos", "plaquetas"), ("torrente", "un latido que se acelera"), "sube por la carótida, tira émbolos y redes, falta el aire, crece, y el pulso se dispara",
        "una persecución que se cierra: el arreglo se va llenando hasta que casi no queda hueco", "atasco"),
}
IDENTIDADES.update({k: Identidad(**x) for k, x in jefes.IDENTIDADES.items()})      # los jefes de cada nivel


def parecido(a, b):
    """En qué coinciden dos identidades: tónica, modo, tempo, paso, y los instrumentos que comparten."""
    x, y = IDENTIDADES[a], IDENTIDADES[b]
    igual = []
    if x.tonica == y.tonica:
        igual.append(f"tónica {x.tonica}")
    if x.modo == y.modo:
        igual.append(f"modo {x.modo}")
    if abs(x.bpm - y.bpm) <= 3:
        igual.append(f"tempo {x.bpm:g}/{y.bpm:g}")
    if x.paso == y.paso:
        igual.append(f"paso {x.paso}")
    suena = lambda z: set(z.protagonistas + z.secundarios + z.percusion + z.ambiente)
    igual += sorted(suena(x) & suena(y))
    if set(x.protagonistas) & set(y.protagonistas):
        igual.append("PROTAGONISTA EN COMÚN: " + ", ".join(sorted(set(x.protagonistas) & set(y.protagonistas))))
    return igual


def tabla():
    from motivos import MOTIVOS
    nombre = {m.mundo: m.nombre for m in MOTIVOS}
    filas = ["| Mundo | Lugar | BPM y tonalidad | Compás | Ritmo | Protagonistas | Motivo | Estado |", "|---|---|---|---|---|---|---|---|"]
    for k, i in IDENTIDADES.items():
        filas.append(f"| {i.mundo} | {i.lugar} | {i.bpm:g}, {i.tonica} {i.modo} | {i.compas} | {i.ritmo} | {', '.join(i.protagonistas)} | {nombre.get(k, 'el del piloto')} | {i.estado} |")
    return "\n".join(filas)


def main():
    ap = argparse.ArgumentParser(description="La tabla general de los mundos")
    ap.add_argument("--tabla", action="store_true", help="solo la tabla, en Markdown")
    args = ap.parse_args()
    print(tabla())
    if args.tabla:
        return
    pares = sorted(((len(parecido(a, b)), a, b) for a, b in combinations(IDENTIDADES, 2)), reverse=True)
    print("\nLas parejas que más comparten:")
    for n, a, b in pares[:8]:
        print(f"  {n}: {a} · {b}: {', '.join(parecido(a, b))}")
    chocan = [(a, b) for _, a, b in pares if any("PROTAGONISTA" in x for x in parecido(a, b)) or IDENTIDADES[a].paso == IDENTIDADES[b].paso]
    print("parejas con el mismo protagonista o el mismo paso:", chocan or "ninguna")


if __name__ == "__main__":
    main()

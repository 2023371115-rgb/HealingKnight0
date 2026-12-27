# Prototipo viejo (no se compila)

Los 14 scripts de la primera versión del juego, de antes de la reestructura a `Assets/_Project`.
Ninguna escena, prefab ni asset los usa: se comprobó por GUID.

Están aquí, en una carpeta terminada en `~`, porque **Unity no importa ni compila las carpetas que
terminan en `~`**. Se movieron el 27 dic 2026 por dos razones:

1. Usaban el `Input` viejo (`Input.GetAxisRaw`, `Input.GetKeyDown`, `Input.mousePosition`), que obligaba a
   dejar *Active Input Handling* en **Both**. En Android eso no está soportado y Unity avisa en cada build.
   El juego de verdad (`Assets/_Project`) usa solo el Input System nuevo, así que ahora la opción está en
   **Input System Package (New)**.
2. `PruebaDebug.cs` era el que sacaba el aviso `CS0618: FindObjectsByType<T>(FindObjectsSortMode) is obsolete`.

Si alguna vez los quieres de vuelta, basta con mover la carpeta a un nombre sin `~`, pero entonces hay que
volver a poner *Active Input Handling* en **Both** o portarlos al Input System nuevo.

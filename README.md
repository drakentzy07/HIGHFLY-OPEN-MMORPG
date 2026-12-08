# HIGHFLY — OPEN MMORPG P0

Proyecto independiente de evaluación de la demo original Open MMORPG v1.7.0.

## Estado
No hay APK ni juego WebGL compilado todavía. El paquete oficial requiere importación en un proyecto Unity 6 URP y una licencia válida para compilar.

## Origen fijado
- https://github.com/open-mmorpg/OpenMMORPG/releases/tag/v1.7.0
- https://github.com/open-mmorpg/OpenMMORPG/blob/master/README.md
- https://github.com/open-mmorpg/OpenMMORPG/blob/master/Demo/CREDITS.md

No se redistribuyen aquí recursos de terceros hasta comprobar sus licencias. No se incluyen credenciales.

## Preparación P0
1. Crear un proyecto Unity 6000.0 LTS (URP).
2. Importar OpenMMORPG-v1.7.0.unitypackage desde la release oficial.
3. Tools > Open MMORPG > Install > Import Project Settings.
4. En Demo Welcome, seleccionar Use Demo Render Pipeline.
5. Añadir las escenas de demo; colocar 00Init-Singleplayer primero, seguido de 01Home-Singleplayer, DemoMap y DemoDungeon. Conservar las demás escenas requeridas por el kit.
6. Ejecutar el modo singleplayer antes de modificar controles, arte o habilidades.
7. Validar licencias de distribución y compatibilidad WebGL/Android. Para Android, instalar Android Build Support, SDK/NDK y OpenJDK.
8. Configurar licencia de Unity en GitHub Secrets según https://game.ci/docs/github/activation/ (nunca en archivos públicos).

Objetivos: WebGL para Pages (experimental en Android) y APK Android ARM64. No se requiere servidor en P0 singleplayer.

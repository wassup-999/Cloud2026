# MontgomeryMichael_Lab08

Incluye el módulo Cloud Code `Tienda`, Remote Config `S08-rivales-npc.rc`, el cliente Unity y evidencias locales. No contiene credenciales ni las carpetas `bin/` y `obj/`.

Validación local: `dotnet build Tienda.sln --no-restore -m:1` pasó con 0 advertencias y 0 errores; Unity compiló sin errores. `dotnet test` inició VSTest pero no entregó resultados en más de 45 s y se detuvo; queda pendiente.

Pendiente para cerrar validación cloud: recuperar autenticación `ugs`, otorgar el rol Remote Config Admin autorizado, desplegar `S08-rivales-npc.rc` y `Tienda.sln`, verificar endpoints, ejecutar los cinco probes del paso 9 y adjuntar capturas reales de Dashboard/console. No se simulan evidencias de nube.

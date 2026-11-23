# Convex, Constraints y Damping aplicados al cohete

Configurado en `Assets/Escenas/SampleScene.unity` y en `Assets/CoheteVoxel/Flight/CoheteJugador.prefab`. La versión del proyecto es Unity 6000.6.0f1. La documentación XML local de PhysicsModule confirma las propiedades `MeshCollider.convex`, `Rigidbody.constraints`, `Rigidbody.linearDamping` y `Rigidbody.angularDamping`.

## 1. Mesh Collider con Convex

La jerarquía de colisión queda así:

```text
Nave                              ← único Rigidbody + NaveController
└── FlightColliders
    ├── Convex_Casco               ← Mesh Collider / Convex ✓
    ├── Convex_Hombro              ← Mesh Collider / Convex ✓
    ├── Convex_Nariz               ← Mesh Collider / Convex ✓
    ├── Convex_Aletas_X            ← Mesh Collider / Convex ✓
    ├── Convex_Aletas_Z            ← Mesh Collider / Convex ✓
    └── Convex_Base_Motores        ← Mesh Collider / Convex ✓
```

Selecciona cualquiera de esos seis hijos. En el Inspector verás **Mesh Collider**, una malla asignada y **Convex** activado. **Is Trigger** queda desactivado para que los contactos sean sólidos. Los colliders hijos comparten el Rigidbody del objeto principal; no necesitan Rigidbody individual.

Convex construye una envolvente convexa para las colisiones. Se utiliza para que estas mallas de colisión trabajen con el Rigidbody dinámico de la nave. El proyecto usa seis volúmenes simples en vez de envolver de una vez toda la nave: así se preserva la disposición de casco, aletas y base. La geometría visible sigue siendo el modelo voxel detallado.

Las mallas de colisión tienen 12 triángulos cada una. Inicialmente se referencia el cubo incorporado de Unity; al actualizar el editor se genera `Flight/CollisionMeshes/RocketUnitHull.asset`, una malla equivalente de ocho vértices que comparten los seis colliders. La posición y escala de cada hijo reproducen las dimensiones anteriores, conservando el equilibrio.

Los seis **Box Colliders** antiguos de FlightColliders están desactivados y sirven como plantillas de dimensiones para los scripts. No generan contactos duplicados. Las mallas convexas son los colliders físicos activos.

**Para hacerlo manualmente en otro objeto:** crea un hijo, añade **Add Component > Physics > Mesh Collider**, asigna una malla simple en **Mesh**, activa **Convex** y ajusta el Transform para cubrir su parte del modelo. Coloca un Rigidbody en el padre común.

## 2. Constraints del objeto principal

Selecciona **Nave > Rigidbody > Constraints**. El estado inicial está configurado así:

| Opción | X | Y | Z |
| --- | --- | --- | --- |
| Freeze Position | ✓ | libre | ✓ |
| Freeze Rotation | ✓ | ✓ | ✓ |

Esto permite que la nave suba y caiga sobre su eje de lanzamiento sin deriva lateral o inclinación de contacto. Las restricciones afectan al cuerpo completo, incluyendo sus colliders hijos.

Al dar una orden intencional A/D o de stick **en el aire y con los motores activos**, `NaveController` cambia al vuelo lateral:

| Opción | X | Y | Z |
| --- | --- | --- | --- |
| Freeze Position | libre | libre | ✓ |
| Freeze Rotation | ✓ | ✓ | libre |

Así la nave puede desplazarse en el plano XY e inclinarse alrededor de Z. **R** restablece la posición inicial y las restricciones verticales. El código utiliza `RigidbodyConstraints`; verás cambiar las casillas durante Play Mode según ese estado.

## 3. Damping / Drag del Rigidbody

El término es **Damping**: amortiguación. En Unity 6 los campos se llaman **Linear Damping** y **Angular Damping**; corresponden a los nombres anteriores **Drag** y **Angular Drag**.

Selecciona **Nave > Rigidbody**:

| Campo | Valor del proyecto | Efecto |
| --- | ---: | --- |
| Mass | 1.5 | Masa usada por las fuerzas de propulsión |
| Linear Damping | 0.2 | Reduce gradualmente la velocidad de traslación |
| Angular Damping | 0.6 | Reduce gradualmente la velocidad de giro |
| Use Gravity | activado | La nave cae cuando el empuje no compensa su peso |
| Is Kinematic | desactivado | Permite que las fuerzas y los contactos muevan la nave |
| Collision Detection | Continuous Speculative | Detección continua adecuada a los colliders convexos |

Una amortiguación mayor frena más la velocidad. La gravedad y el empuje siguen actuando. El bloqueo de desplazamiento se consigue con **Constraints**; Damping modera la velocidad en los ejes que están libres.

El controlador ya no sobrescribe los valores de Damping en `Awake`. Por tanto, tus cambios en el Rigidbody se respetan al iniciar el juego. S/LT recorta la potencia de los motores. El giro lo produce la diferencia de empuje entre motores en el aire; la amortiguación del Rigidbody actúa junto con las fuerzas reales.

**Para observar su efecto:** configura los valores fuera de Play Mode, entra al juego, inclina con A/D para liberar el giro y compara cómo se frena al soltar. Los cambios hechos durante Play Mode son temporales, como los demás ajustes normales del Inspector de Unity.

## Actualización y verificación

Usa **Assets > Refresh** fuera de Play Mode y recarga SampleScene si conservas una versión anterior en memoria. El menú **Tools > Cohete Voxel > Aplicar Convex Constraints y Damping** verifica y persiste las mallas de colisión en la escena y el prefab, conservando los valores actuales de Damping.

La revisión estática valida seis Mesh Colliders Convex con malla asignada, seis plantillas Box desactivadas, un Rigidbody principal, las restricciones iniciales, Damping 0.2/0.6 y la topología cerrada de la malla generada. El código compila contra las bibliotecas instaladas de Unity. Las pruebas de motor/combustible y política vertical siguen pasando.

También se corrigió el verificador anterior, que intentaba crear una escena de Play Mode desde edición. Ahora usa `EditorSceneManager.NewScene`, suspende y restaura temporalmente los cuerpos/colliders existentes, y simula únicamente la copia de prueba y su plataforma. Su reporte nativo se actualiza al ejecutar el menú de verificación de equilibrio; no se considera aprobado sin un `PASS` en `balance_report.json`.

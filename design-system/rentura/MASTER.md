# Rentura — sistema visual

## Producto y patrón

SaaS web responsive de administración de alquileres para propietarios e inquilinos. Usar un patrón
**Feature-Rich Showcase**: propuesta de valor clara, cuatro a seis beneficios concretos, cómo
funciona, confianza/seguridad y CTA final. La navegación y los mensajes deben dejar claro qué
obtiene cada rol.

## Marca: tokens semánticos

La paleta la definió el usuario y prevalece sobre cualquier recomendación automática del catálogo:

| Token               | Valor     | Uso                                                                            |
| ------------------- | --------- | ------------------------------------------------------------------------------ |
| `brand-forest`      | `#123B2E` | Acciones primarias, navegación y enlaces activos                               |
| `brand-forest-deep` | `#10231B` | Hero oscuro y superficies de marca                                             |
| `brand-ink`         | `#101713` | Texto principal                                                                |
| `brand-green`       | `#527B44` | Acciones secundarias, enlaces y estados seleccionados                          |
| `brand-green-light` | `#7BA36A` | Foco e iconos en superficies oscuras; evitar texto pequeño sobre fondos claros |
| `surface`           | `#FFFFFF` | Tarjetas y formularios                                                         |
| `canvas`            | `#F5F6F1` | Fondo cálido general                                                           |
| `border`            | `#DFE6DA` | Separadores y límites                                                          |

Mantener buen contraste: texto normal ≥4.5:1 y controles/iconos informativos claramente
distinguibles. Color no debe ser el único indicador de estado.

## Tipografía y ritmo

- Dupla tipográfica aprobada y autoalojada en `public/fonts/`: **Fraunces** (`--font-display`, serif
  editorial con ejes variables) para titulares y cifras clave, y **Plus Jakarta Sans**
  (`--font-sans`) para cuerpo, controles, tablas y navegación.
- Escala orientativa: 12/14/16/18/24/32/48/64 px con `tabular-nums` en montos, fechas y porcentajes.
  Hero puede usar una escala fluida, párrafos largos no deben superar 65–75 caracteres de ancho.
- Espaciado en pasos de 4/8 px; secciones de landing generosas, dashboard con densidad media-alta y
  jerarquía consistente.

## Componentes e interacción

- Un sistema de iconos Lucide por superficie, tamaño base 16–20 px, alineación consistente. No usar
  emojis ni glifos Unicode como iconos de navegación.
- Un icono por enlace de navegación; controles icon-only necesitan nombre accesible y estado
  accesible.
- Acciones primarias verde bosque; verde secundario para estados seleccionados y detalles. El estado
  no debe depender únicamente del color.
- Estados loading, vacío, error y éxito; formularios con labels, error asociado a su campo, foco
  visible y feedback de envío.
- Transiciones discretas de 150–200 ms; respetar `prefers-reduced-motion`.
- Evitar glassmorphism, sombras pesadas, gradientes decorativos y métricas demo presentadas como
  datos reales.

## Responsive y semántica

- Verificar 375, 768, 1024 y 1440 px; no debe aparecer scroll horizontal.
- Landing con CTA claro en primer pantallazo y navegación móvil funcional.
- Usar una jerarquía de headings secuencial, regiones semánticas, controles nativos y foco de
  teclado visible.
- Navbar sticky/fixed no puede tapar el primer heading ni el foco.

## Dashboard y visualización

- Priorizar cifras, tendencia y contexto en tarjetas; evitar gráficas si aún no existen datos
  reales.
- Para series mensuales usar línea o barras con etiquetas y alternativa textual; no depender del
  color para transmitir valores.
- Estados de tickets usan etiqueta textual más color; prioridad de emergencia requiere una
  advertencia explícita, no solo rojo.

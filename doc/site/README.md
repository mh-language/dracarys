# Dracarys documentation site

This static site presents the architecture, acceptance scenarios, proposed HTTP contract, and brand. It uses plain HTML, CSS, and JavaScript without a build step.

Start a local preview from the repository root.

```sh
python3 -m http.server 8765 --bind 127.0.0.1
```

Open [the documentation site](http://127.0.0.1:8765/doc/site/). Serving the repository root keeps links to the solution, OpenAPI file, and implementation progress working. The references point to the existing sources in `doc/` and `specs/`.

The [Docker architecture map](http://127.0.0.1:8765/doc/site/#arquitetura) follows execution, repair, and migration through the planned Compose services. Each scenario can play automatically or be explored one step at a time.

The flat logo has a transparent background. Download the symbol as an editable SVG or a 1024 × 1024 PNG. The SVGs also include a horizontal wordmark for dark backgrounds and a monochrome mark for light backgrounds.

The opening banner uses the original 3D illustration generated with ImageGen, stored as `assets/dracarys-hero.webp`.

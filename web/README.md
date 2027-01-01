# E445 Web Portal & Browser Demo

This folder contains a standalone responsive project page (`index.html`) and a lightweight playable browser adaptation (`game.html`). The browser adaptation is a 2D canvas-based prototype inspired by the desktop game's setting; it is not the Godot 3D build compiled to WebAssembly.

## Run locally
Open `index.html` in a modern browser, then choose **Play Browser Demo**. For best results, serve this folder through a local static HTTP server.

## GitHub Pages
The workflow at `.github/workflows/deploy-web.yml` publishes this folder whenever it changes on `godot-4.3-playable-build`. In repository Settings → Pages, choose **GitHub Actions** as the build and deployment source. After the workflow succeeds, the page is available at `https://razyoamir-ux.github.io/E445-The-Last-Era/`.

## Controls
WASD moves, mouse aims, click fires, R reloads, Esc pauses. Three waves are included.

import { RendererRuntime } from "./runtime/RendererRuntime";
import "./styles/global.css";

const root =
  document.getElementById("renderer-root");

if (!root) {
  throw new Error(
    "The renderer root element was not found."
  );
}

const runtime = new RendererRuntime(root);
runtime.start();

window.addEventListener(
  "beforeunload",
  () => runtime.stop(),
  { once: true }
);

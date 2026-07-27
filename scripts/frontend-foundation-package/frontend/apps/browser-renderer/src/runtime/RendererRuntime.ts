export class RendererRuntime {
  public constructor(
    private readonly root: HTMLElement
  ) {}

  public start(): void {
    this.root.innerHTML = `
      <section class="renderer-status">
        <strong>NOVIQ RTG</strong>
        <span>Browser renderer ready</span>
      </section>
    `;
  }

  public stop(): void {
    this.root.replaceChildren();
  }
}

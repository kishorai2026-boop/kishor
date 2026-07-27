export interface TemplateRuntimeContext {
  readonly channelId: string;
  readonly layerId: string;
  readonly payload: Readonly<Record<string, unknown>>;
}

export interface TemplateModule {
  mount(
    element: HTMLElement,
    context: TemplateRuntimeContext
  ): void | Promise<void>;

  update?(
    context: TemplateRuntimeContext
  ): void | Promise<void>;

  unmount?(): void | Promise<void>;
}

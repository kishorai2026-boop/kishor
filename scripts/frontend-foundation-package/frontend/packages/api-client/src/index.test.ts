import {
  afterEach,
  describe,
  expect,
  it,
  vi
} from "vitest";
import { NoviqApiClient } from "./index";

describe("NoviqApiClient", () => {
  afterEach(() => {
    vi.restoreAllMocks();
  });

  it("normalizes the base URL", async () => {
    const fetchMock = vi
      .spyOn(globalThis, "fetch")
      .mockResolvedValue(
        new Response(
          JSON.stringify({
            application: "Noviq.Rtg.Api",
            version: "1.0.0",
            environment: "Testing",
            framework: ".NET",
            operatingSystem: "Windows",
            processArchitecture: "X64",
            startedAtUtc: new Date().toISOString()
          }),
          {
            status: 200,
            headers: {
              "content-type": "application/json"
            }
          }
        )
      );

    const client = new NoviqApiClient({
      baseUrl: "http://localhost:5109/"
    });

    await client.getSystemInfo();

    expect(fetchMock).toHaveBeenCalledWith(
      "http://localhost:5109/api/system/info",
      expect.any(Object)
    );
  });
});

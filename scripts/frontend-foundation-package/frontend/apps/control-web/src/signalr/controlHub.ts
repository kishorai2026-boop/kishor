import {
  HubConnectionBuilder,
  LogLevel,
  type HubConnection
} from "@microsoft/signalr";
import { environment } from "../config/environment";

let connection: HubConnection | null = null;

export function getControlHubConnection(): HubConnection {
  connection ??= new HubConnectionBuilder()
    .withUrl(
      environment.controlHubUrl,
      {
        withCredentials: true
      }
    )
    .withAutomaticReconnect([
      0,
      2_000,
      5_000,
      10_000,
      30_000
    ])
    .configureLogging(LogLevel.Information)
    .build();

  return connection;
}

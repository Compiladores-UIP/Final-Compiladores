import { spawn, execFileSync } from "node:child_process";
import { fileURLToPath } from "node:url";
import path from "node:path";
const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), "..");
const children = [];
let closing = false;
function run(command, args) {
  const child = spawn(command, args, {
    cwd: root,
    stdio: "inherit",
    windowsHide: true,
  });
  children.push(child);
  child.on("error", (e) => {
    console.error(e.message);
    close(1);
  });
  child.on("exit", (code) => {
    if (!closing) close(code ?? 1);
  });
  return child;
}
function close(code = 0) {
  if (closing) return;
  closing = true;
  for (const child of children) {
    if (child.exitCode !== null) continue;
    if (process.platform === "win32")
      spawn("taskkill", ["/pid", String(child.pid), "/T", "/F"], {
        windowsHide: true,
        stdio: "ignore",
      });
    else child.kill("SIGTERM");
  }
  setTimeout(() => process.exit(code), 800);
}
process.on("SIGINT", () => close());
process.on("SIGTERM", () => close());
async function available() {
  try {
    return (
      await fetch("http://127.0.0.1:5090/health", {
        signal: AbortSignal.timeout(1000),
      })
    ).ok;
  } catch {
    return false;
  }
}
if (!(await available())) {
  try {
    execFileSync("dotnet", ["tool", "restore"], {
      cwd: root,
      stdio: "inherit",
      windowsHide: true,
    });
  } catch {
    console.error(
      "No se pudo restaurar dotnet-ef. Comprueba el SDK .NET 10 y NuGet.",
    );
    process.exit(1);
  }
  run("dotnet", [
    "run",
    "--project",
    "backend/Forja.Api",
    "--no-launch-profile",
    "--urls",
    "http://127.0.0.1:5090",
  ]);
  let ready = false;
  for (let i = 0; i < 120 && !closing; i++) {
    if (await available()) {
      ready = true;
      break;
    }
    await new Promise((r) => setTimeout(r, 500));
  }
  if (!ready) {
    console.error("El backend no inició. Comprueba SQL Server y .NET 10.");
    close(1);
  }
} else console.log("Forja: reutilizando backend disponible en 5090.");
if (!closing) {
  let webReady = false;
  try {
    const response = await fetch("http://localhost:3000", {
      signal: AbortSignal.timeout(3000),
    });
    webReady = response.ok && (await response.text()).includes("Forja");
  } catch {}
  if (webReady) console.log("Forja: reutilizando interfaz disponible en 3000.");
  else
    run(process.execPath, [
      "node_modules/next/dist/bin/next",
      "dev",
      "--hostname",
      "0.0.0.0",
    ]);
}

import { LogLevel, WorkerMailer } from "@workermailer/smtp";

export async function sendBrevo(env, email, message) {
  const client = await WorkerMailer.connect({
    host: "smtp-relay.brevo.com",
    port: 465,
    secure: true,
    authType: ["plain", "login"],
    credentials: { username: env.BREVO_SMTP_LOGIN, password: env.BREVO_SMTP_PASSWORD },
    logLevel: LogLevel.NONE,
    socketTimeoutMs: 5000,
    responseTimeoutMs: 5000,
  });
  try {
    await client.send({ from: { name: "Forja", email: env.MAIL_FROM }, to: { email }, ...message });
  } finally {
    await client.close();
  }
}

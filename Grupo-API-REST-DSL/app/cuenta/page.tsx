import type { Metadata } from "next";
import { headers } from "next/headers";
import { redirect } from "next/navigation";
import { AccountScreen } from "./screen";
import { findExample } from "../../lib/dsl-examples";

export const metadata: Metadata = { title: "Cuenta · Forja" };

export default async function AccountPage({ searchParams }: { searchParams: Promise<{ ejemplo?: string | string[] }> }) {
  const requestHeaders = await headers();
  const exampleId = findExample((await searchParams).ejemplo)?.id;
  const production = new URL("https://forja-eight-mu.vercel.app/cuenta");
  if (process.env.VERCEL === "1" && requestHeaders.get("host") !== production.host) {
    if (exampleId) production.searchParams.set("ejemplo", exampleId);
    redirect(production.href);
  }
  return <AccountScreen nonce={requestHeaders.get("x-forja-nonce") ?? undefined} exampleId={exampleId} />;
}

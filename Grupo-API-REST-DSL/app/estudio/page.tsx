import type { Metadata } from "next";
import { headers } from "next/headers";
import Studio from "../studio";
import { findExample } from "../../lib/dsl-examples";

export const metadata: Metadata = { title: "Estudio · Forja" };

export default async function StudyPage({ searchParams }: { searchParams: Promise<{ ejemplo?: string | string[]; recurso?: string | string[] }> }) {
  await headers();
  const { ejemplo, recurso } = await searchParams;
  const resourceId = typeof recurso === "string" && /^[1-9][0-9]{0,9}$/.test(recurso) ? Number(recurso) : undefined;
  return <Studio initialExample={findExample(ejemplo)?.id} initialResource={resourceId} />;
}

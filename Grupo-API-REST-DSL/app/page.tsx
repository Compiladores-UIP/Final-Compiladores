import { headers } from "next/headers";
import { redirect } from "next/navigation";
import { StudioEntrance } from "./studio-entrance";
import { findExample } from "../lib/dsl-examples";

export default async function Page({ searchParams }: { searchParams: Promise<{ ejemplo?: string | string[]; recurso?: string | string[] }> }) {
  await headers();
  const { ejemplo, recurso } = await searchParams;
  const example = findExample(ejemplo);
  if (example) redirect(`/estudio?ejemplo=${example.id}`);
  if (typeof recurso === "string" && /^[1-9][0-9]{0,9}$/.test(recurso)) redirect(`/estudio?recurso=${recurso}`);
  return <StudioEntrance />;
}

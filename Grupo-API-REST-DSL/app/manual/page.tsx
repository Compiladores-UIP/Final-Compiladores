import type { Metadata } from "next";
import { ManualReader } from "./reader";

export const dynamic = "force-dynamic";
export const metadata: Metadata = {
  title: "Manual de Forja",
  description: "Guía ilustrada para escribir el DSL, compilar y operar una API REST en Forja.",
};

export default function ManualPage() {
  return <ManualReader />;
}

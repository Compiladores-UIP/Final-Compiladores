"use client";
import { useState } from "react";
import {
  Database,
  Plus,
  PencilSimple,
  Trash,
  ArrowClockwise,
  ArrowUpRight,
  MagnifyingGlass,
} from "@phosphor-icons/react";
import type { useStudio } from "../lib/use-studio";

type Studio = ReturnType<typeof useStudio>;
export function BusinessData({
  studio,
}: {
  studio: Pick<
    Studio,
    | "active"
    | "defs"
    | "result"
    | "records"
    | "dataLoading"
    | "dataError"
    | "requestBusy"
    | "busy"
    | "pickDefinition"
    | "setPage"
    | "openRecordForm"
    | "deleteRecord"
    | "refreshRecords"
  >;
}) {
  const {
    active,
    defs,
    result,
    records,
    dataLoading,
    dataError,
    requestBusy,
    busy,
    pickDefinition,
    setPage,
    openRecordForm,
    deleteRecord,
    refreshRecords,
  } = studio;
  const [search, setSearch] = useState("");
  const visible = records.filter((r) =>
    Object.values(r).some((v) =>
      String(v).toLowerCase().includes(search.toLowerCase()),
    ),
  );
  const published = Boolean(active?.publishedCompilationId);
  return (
    <section
      className="management data-workspace"
      aria-label="Datos de negocio"
    >
      <div className="data-heading">
        <div>
          <span className="eyebrow">RECURSOS EN EJECUCIÓN</span>
          <h2>{active?.name || "Selecciona un recurso"}</h2>
          <p>Consulta y administra sus registros.</p>
        </div>
        <label className="data-resource-select">
          Recurso
          <select
            aria-label="Recurso de datos"
            value={active?.id ?? ""}
            disabled={requestBusy || busy}
            onChange={(e) => {
              const d = defs.find((d) => d.id === Number(e.target.value));
              if (d) {
                setSearch("");
                void pickDefinition(d);
              }
            }}
          >
            {!active && <option value="">Seleccionar</option>}
            {defs.map((d) => (
              <option key={d.id} value={d.id}>
                {d.name}
                {d.publishedCompilationId ? "" : " · sin publicar"}
              </option>
            ))}
          </select>
        </label>
      </div>
      {!published ? (
        <div className="empty-state">
          <Database size={35} />
          <h2>Primero, da forma a tu recurso</h2>
          <p>Define sus campos y compila para habilitar el CRUD de su API.</p>
          <button
            className="button primary"
            onClick={() => setPage("Compilador")}
          >
            Abrir compilador
          </button>
        </div>
      ) : (
        <>
          <div className="data-toolbar">
            <div className="search">
              <MagnifyingGlass size={16} />
              <input
                aria-label="Buscar registros"
                placeholder="Buscar en los registros…"
                value={search}
                onChange={(e) => setSearch(e.target.value)}
              />
            </div>
            <div className="data-actions">
              <button
                className="button"
                disabled={
                  dataLoading ||
                  requestBusy ||
                  !result.ast.operations.includes("GET")
                }
                onClick={refreshRecords}
              >
                <ArrowClockwise size={15} />
                Actualizar
              </button>
              {result.ast.operations.includes("POST") && (
                <button
                  className="button primary"
                  disabled={dataLoading || requestBusy}
                  onClick={() => openRecordForm()}
                >
                  <Plus size={16} />
                  Nuevo registro
                </button>
              )}
            </div>
          </div>
          {dataError && (
            <div className="data-error" role="alert">
              {dataError}
              <button onClick={refreshRecords}>Reintentar</button>
            </div>
          )}
          {dataLoading ? (
            <div className="data-loading" role="status">
              Consultando registros…
            </div>
          ) : !result.ast.operations.includes("GET") ? (
            <div className="empty-state">
              <Database size={32} />
              <h2>La lectura no está declarada</h2>
              <p>
                Añade GET en OPERACIONES y compila para consultar los registros.
              </p>
            </div>
          ) : visible.length ? (
            <div className="records-scroll">
              <table>
                <thead>
                  <tr>
                    {result.ast.fields.map((f) => (
                      <th key={f.name}>{f.name}</th>
                    ))}
                    <th>ACCIONES</th>
                  </tr>
                </thead>
                <tbody>
                  {visible.map((r) => (
                    <tr key={String(r.id)}>
                      {result.ast.fields.map((f) => (
                        <td key={f.name} title={String(r[f.name] ?? "")}>
                          {f.type === "booleano" ? (
                            <span
                              className={
                                r[f.name] ? "value-true" : "value-false"
                              }
                            >
                              {r[f.name] ? "Sí" : "No"}
                            </span>
                          ) : (
                            String(r[f.name] ?? "—")
                          )}
                        </td>
                      ))}
                      <td>
                        <div className="record-actions">
                          {result.ast.operations.includes("PUT") && (
                            <button
                              title="Editar registro"
                              disabled={requestBusy}
                              onClick={() => openRecordForm(r)}
                            >
                              <PencilSimple size={16} />
                              Editar
                            </button>
                          )}
                          {result.ast.operations.includes("DELETE") && (
                            <button
                              title="Eliminar registro"
                              disabled={requestBusy}
                              onClick={() => deleteRecord(r)}
                            >
                              <Trash size={16} />
                              Eliminar
                            </button>
                          )}
                        </div>
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          ) : (
            <div className="empty-state">
              <Database size={36} />
              <h2>
                {search ? "Ningún registro coincide" : "Tu recurso está listo"}
              </h2>
              <p>
                {search
                  ? "Prueba con otra búsqueda."
                  : "Crea el primer registro con el formulario de Nuevo registro."}
              </p>
            </div>
          )}
          <div className="data-caption">
            <span>
              {visible.length} {visible.length === 1 ? "registro" : "registros"}
              {search ? ` de ${records.length}` : ""} · {active?.name}
            </span>
            <a
              href={`/backend/runtime/${active?.id}/swagger/index.html`}
              target="_blank"
              rel="noreferrer"
            >
              Ver API en Swagger
              <ArrowUpRight size={13} />
            </a>
          </div>
        </>
      )}
    </section>
  );
}

export function RecordForm({
  studio,
}: {
  studio: Pick<
    Studio,
    | "selected"
    | "result"
    | "recordForm"
    | "setRecordForm"
    | "formRecordId"
    | "formError"
    | "fieldErrors"
    | "requestBusy"
    | "saveRecordForm"
    | "setModal"
  >;
}) {
  const {
    selected,
    result,
    recordForm,
    setRecordForm,
    formRecordId,
    formError,
    fieldErrors,
    requestBusy,
    saveRecordForm,
    setModal,
  } = studio;
  return (
    <>
      <span className="eyebrow">
        {formRecordId === null ? "NUEVO REGISTRO" : "EDITAR REGISTRO"}
      </span>
      <h2>
        {formRecordId === null
          ? `Crear ${selected}`
          : `Editar ${selected} #${formRecordId}`}
      </h2>
      <p>Los campos corresponden al esquema de tu recurso publicado.</p>
      <form
        className="business-form"
        onSubmit={(e) => {
          e.preventDefault();
          void saveRecordForm();
        }}
      >
        <fieldset disabled={requestBusy}>
          {result.ast.fields
            .filter((f) => f.name !== "id")
            .map((f) => {
              const errors = Object.entries(fieldErrors)
                .filter(
                  ([key]) =>
                    key.toLowerCase() === f.name.toLowerCase() ||
                    key.toLowerCase().endsWith("." + f.name.toLowerCase()),
                )
                .flatMap(([, messages]) => messages);
              const id = "business-field-" + f.name;
              return (
                <div className="business-field" key={f.name}>
                  <label htmlFor={id}>
                    {f.name[0].toUpperCase() +
                      f.name.slice(1).replaceAll("_", " ")}
                    <span>{f.type}</span>
                  </label>
                  {f.type === "booleano" ? (
                    <label className="boolean-input">
                      <input
                        id={id}
                        type="checkbox"
                        checked={Boolean(recordForm[f.name])}
                        onChange={(e) =>
                          setRecordForm((v) => ({
                            ...v,
                            [f.name]: e.target.checked,
                          }))
                        }
                      />{" "}
                      {recordForm[f.name] ? "Sí" : "No"}
                    </label>
                  ) : (
                    <input
                      id={id}
                      type={
                        f.type === "entero" || f.type === "decimal"
                          ? "number"
                          : f.type === "fecha"
                            ? "datetime-local"
                            : "text"
                      }
                      value={String(recordForm[f.name] ?? "")}
                      required
                      maxLength={f.type === "texto" ? 255 : undefined}
                      step={
                        f.type === "entero"
                          ? 1
                          : f.type === "decimal"
                            ? 0.01
                            : f.type === "fecha"
                              ? 0.001
                              : undefined
                      }
                      min={f.type === "entero" ? -2147483648 : undefined}
                      max={f.type === "entero" ? 2147483647 : undefined}
                      aria-invalid={errors.length > 0}
                      aria-describedby={
                        errors.length ? id + "-error" : undefined
                      }
                      onChange={(e) =>
                        setRecordForm((v) => ({
                          ...v,
                          [f.name]: e.target.value,
                        }))
                      }
                    />
                  )}{" "}
                  {errors.length > 0 && (
                    <div id={id + "-error"} className="field-error">
                      {errors.join(" ")}
                    </div>
                  )}
                </div>
              );
            })}
          {formError && (
            <div className="data-error" role="alert">
              {formError}
            </div>
          )}
          <div className="form-actions">
            <button
              className="button"
              type="button"
              onClick={() => setModal("")}
            >
              Cancelar
            </button>
            <button className="button primary" type="submit">
              {requestBusy
                ? "Guardando…"
                : formRecordId === null
                  ? "Crear registro"
                  : "Guardar cambios"}
            </button>
          </div>
        </fieldset>
      </form>
    </>
  );
}

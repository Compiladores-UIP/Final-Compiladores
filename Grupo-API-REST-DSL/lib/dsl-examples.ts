export const examples = [
  {
    id: "inventario", title: "Inventario", name: "Producto", route: "productos",
    description: "Registra precios y cantidades para un catálogo de productos.",
    fields: ["nombre: texto", "precio: decimal", "stock: entero"],
    operations: ["GET", "POST", "PUT", "DELETE"],
    sample: { nombre: "Cuaderno", precio: 3.75, stock: 24 },
  },
  {
    id: "tareas", title: "Lista de tareas", name: "Tarea", route: "tareas",
    description: "Marca tareas como completadas y asigna una fecha límite.",
    fields: ["titulo: texto", "terminada: booleano", "vence: fecha"],
    operations: ["GET", "POST", "PUT", "DELETE"],
    sample: { titulo: "Revisar el inventario", terminada: false, vence: "2026-12-01T14:00:00Z" },
  },
  {
    id: "biblioteca", title: "Biblioteca", name: "Libro", route: "libros",
    description: "Administra títulos, autores y ejemplares disponibles.",
    fields: ["titulo: texto", "autor: texto", "ejemplares: entero"],
    operations: ["GET", "POST", "PUT"],
    sample: { titulo: "El jardín secreto", autor: "Frances Hodgson Burnett", ejemplares: 2 },
  },
  {
    id: "categorias", title: "Catálogo de categorías", name: "Categoria", route: "categorias",
    description: "Expón un modelo que solo admite consultas.",
    fields: ["nombre: texto", "visible: booleano"],
    operations: ["GET"],
    sample: null,
  },
] as const;

export type DslExample = (typeof examples)[number];
export function findExample(id: unknown) {
  return examples.find((example) => example.id === id);
}

export function exampleSource(example: DslExample, name: string = example.name) {
  return `RECURSO ${name} {\n  id: entero\n  ${example.fields.join("\n  ")}\n}\n\nOPERACIONES { ${example.operations.join(" ")} }`;
}

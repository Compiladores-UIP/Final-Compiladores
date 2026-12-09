const collectionPath = /^api\/[a-z][a-z0-9_]{0,65}$/;
export const pageLimit = 100;

export function collectionQuery(method, path, params) {
  if (!["GET", "HEAD"].includes(method) || !collectionPath.test(path)) return null;
  if (!params.size) return { after: 0, limit: 1000, paginated: false };
  for (const key of params.keys()) {
    if ((key !== "after" && key !== "limit") || params.getAll(key).length !== 1) return null;
  }
  const after = params.get("after") ?? "0";
  const limit = params.get("limit") ?? String(pageLimit);
  if (!/^(?:0|[1-9][0-9]{0,9})$/.test(after) || !/^[1-9][0-9]{0,2}$/.test(limit) || Number(limit) > pageLimit) return null;
  return { after: Number(after), limit: Number(limit), paginated: true };
}

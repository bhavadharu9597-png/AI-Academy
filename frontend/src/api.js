export async function api(path, data) {
  const res = await fetch("/api/" + path, {
    method: data === undefined ? "GET" : "POST",
    headers: {
      "Content-Type": "application/json",
      Authorization: "Bearer " + (sessionStorage.token || ""),
    },
    body: JSON.stringify(data),
  });
  const body = await res.json().catch(() => ({}));
  if (res.status === 401 && sessionStorage.token) {
    delete sessionStorage.token;
    location.reload();
  }
  if (!res.ok)
    throw Error(
      body.error ||
        {
          403: "Finish the previous step to unlock this page.",
          429: "Too many requests. Please wait a minute.",
        }[res.status] ||
        "Request failed. Check your input or reload.",
    );
  return body;
}

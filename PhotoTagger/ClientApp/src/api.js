export async function uploadPhoto(file) {
    const fd = new FormData();
    fd.append('File', file);
    const res = await fetch('/api/Photos/upload', { method: 'POST', body: fd });
    if (!res.ok) throw new Error(await res.text());
    return res.json();
}
export async function searchPhotos(q = '') {
    const url = q ? `/api/Photos/search?q=${encodeURIComponent(q)}` : '/api/Photos/search';
    const res = await fetch(url);
    if (!res.ok) throw new Error(await res.text());
    return res.json();
}
export async function deletePhoto(id) {
    const resp = await fetch(`/api/Photos/${id}`, { method: "DELETE" });
    if (!resp.ok) throw new Error("Silme hatası");
    return await resp.json();
}


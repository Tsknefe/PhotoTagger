function parseErrorMessage(status, text) {
    if (status === 429) {
        return "Çok fazla istek gönderdiniz. Lütfen bir dakika bekleyip tekrar deneyin.";
    }
    if (text) {
        try {
            const json = JSON.parse(text);
            return json.message || json.detail || json.title || json.error || text;
        } catch {
            return text;
        }
    }
    return `İstek başarısız (HTTP ${status})`;
}

export function uploadPhoto(file, onProgress) {
    return new Promise((resolve, reject) => {
        const fd = new FormData();
        fd.append("file", file);

        const xhr = new XMLHttpRequest();
        xhr.open("POST", "/api/Photos/upload");

        xhr.upload.onprogress = (e) => {
            if (e.lengthComputable && onProgress) {
                onProgress(Math.round((e.loaded * 100) / e.total));
            }
        };

        xhr.onload = () => {
            if (xhr.status >= 200 && xhr.status < 300) {
                try {
                    resolve(JSON.parse(xhr.responseText));
                } catch {
                    reject(new Error("Yükleme başarılı ancak yanıt çözümlenemedi."));
                }
            } else {
                reject(new Error(parseErrorMessage(xhr.status, xhr.responseText)));
            }
        };

        xhr.onerror = () => reject(new Error("Sunucuya bağlanılamadı."));
        xhr.send(fd);
    });
}

export async function searchPhotos(q = "") {
    const url = q ? `/api/Photos/search?q=${encodeURIComponent(q)}` : "/api/Photos/search";
    const res = await fetch(url);
    if (!res.ok) {
        throw new Error(parseErrorMessage(res.status, await res.text()));
    }
    return res.json();
}

export async function deletePhoto(id) {
    const res = await fetch(`/api/Photos/${id}`, { method: "DELETE" });
    if (!res.ok) {
        throw new Error(parseErrorMessage(res.status, await res.text()));
    }
    return res.json();
}
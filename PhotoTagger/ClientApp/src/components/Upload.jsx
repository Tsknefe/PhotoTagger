import { useCallback, useRef, useState } from "react";

export default function Upload({ onUploaded }) {
    const [file, setFile] = useState(null);
    const [drag, setDrag] = useState(false);
    const [busy, setBusy] = useState(false);
    const [progress, setProgress] = useState(0);
    const [msg, setMsg] = useState("");
    const inputRef = useRef(null);

    const pickFile = () => inputRef.current?.click();

    const onDrop = useCallback((e) => {
        e.preventDefault();
        e.stopPropagation();
        setDrag(false);
        const f = e.dataTransfer?.files?.[0];
        if (f) setFile(f);
    }, []);

    const onDragOver = (e) => {
        e.preventDefault();
        e.stopPropagation();
        if (!drag) setDrag(true);
    };
    const onDragLeave = (e) => {
        e.preventDefault();
        e.stopPropagation();
        setDrag(false);
    };

    const formatBytes = (b) => {
        if (!b && b !== 0) return "";
        const units = ["B", "KB", "MB", "GB"];
        const i = Math.min(Math.floor(Math.log(b) / Math.log(1024)), units.length - 1);
        return `${(b / Math.pow(1024, i)).toFixed(1)} ${units[i]}`;
    };

    const upload = async () => {
        if (!file) return;
        setBusy(true);
        setProgress(0);
        setMsg("");

        const fd = new FormData();
        // Backend DTO'da [FromForm(Name="file")] var ise küçük 'file' kullan
        fd.append("file", file);

        try {
            const xhr = new XMLHttpRequest();
            xhr.open("POST", "/api/Photos/upload");
            xhr.upload.onprogress = (e) => {
                if (e.lengthComputable) {
                    setProgress(Math.round((e.loaded * 100) / e.total));
                }
            };
            xhr.onload = () => {
                setBusy(false);
                if (xhr.status === 200) {
                    try {
                        const data = JSON.parse(xhr.responseText);
                        setMsg("Yükleme başarılı ");
                        setFile(null);
                        setProgress(0);
                        onUploaded?.(data);
                    } catch {
                        setMsg("Yükleme başarılı, JSON çözümlenemedi.");
                    }
                } else {
                    setMsg(`Hata: ${xhr.responseText || xhr.status}`);
                }
            };
            xhr.onerror = () => {
                setBusy(false);
                setMsg("Yükleme başarısız.");
            };
            xhr.send(fd);
        } catch (e) {
            setBusy(false);
            setMsg(`Hata: ${e.message}`);
        }
    };

    return (
        <div className="upload-card">
            <div
                className={`dropzone ${drag ? "drag" : ""} ${busy ? "disabled" : ""}`}
                onDrop={onDrop}
                onDragOver={onDragOver}
                onDragLeave={onDragLeave}
                onClick={pickFile}
                title="Sürükleyip bırakın veya tıklayın"
            >
                {!file ? (
                    <>
                        <div className="dz-icon">⬆</div>
                        <div className="dz-title">Fotoğraf yükle</div>
                        <div className="dz-sub">Dosyanızı buraya bırakın ya da tıklayın</div>
                    </>
                ) : (
                    <div className="preview">
                        <img src={URL.createObjectURL(file)} alt="" />
                        <div className="meta">
                            <div className="name" title={file.name}>{file.name}</div>
                            <div className="size">{formatBytes(file.size)}</div>
                        </div>
                    </div>
                )}
                <input
                    ref={inputRef}
                    type="file"
                    accept="image/*"
                    onChange={(e) => setFile(e.target.files?.[0] ?? null)}
                    hidden
                    disabled={busy}
                />
            </div>

            {busy && (
                <div className="meter">
                    <div className="fill" style={{ width: `${progress}%` }} />
                </div>
            )}

            <div className="actions">
                <button className="btn ghost" onClick={() => setFile(null)} disabled={busy || !file}>
                    Temizle
                </button>
                <button className="btn primary" onClick={upload} disabled={busy || !file}>
                    {busy ? "Yükleniyor…" : "Yükle"}
                </button>
            </div>

            {msg && <div className={`msg ${msg.startsWith("Hata") ? "err" : "ok"}`}>{msg}</div>}
        </div>
    );
}

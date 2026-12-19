import { useCallback, useEffect, useRef, useState } from "react";
import { useMutation, useQueryClient } from "@tanstack/react-query";
import { uploadPhoto } from "../api";

const MAX_BYTES = 10 * 1024 * 1024; // 10 MB

export default function Upload({ onUploaded }) {
    const [file, setFile] = useState(null);
    const [previewUrl, setPreviewUrl] = useState(null);
    const [drag, setDrag] = useState(false);
    const [progress, setProgress] = useState(0);
    const [msg, setMsg] = useState("");
    const [isError, setIsError] = useState(false);
    const inputRef = useRef(null);
    const queryClient = useQueryClient();

    useEffect(() => {
        if (!file) {
            setPreviewUrl(null);
            return;
        }
        const url = URL.createObjectURL(file);
        setPreviewUrl(url);
        return () => URL.revokeObjectURL(url);
    }, [file]);

    const mutation = useMutation({
        mutationFn: (selectedFile) => uploadPhoto(selectedFile, setProgress),
        onSuccess: (data) => {
            setIsError(false);
            setMsg("Yükleme ve etiketleme başarılı.");
            setFile(null);
            setProgress(0);
            if (inputRef.current) inputRef.current.value = "";
            queryClient.invalidateQueries({ queryKey: ["photos"] });
            onUploaded?.(data);
        },
        onError: (err) => {
            setIsError(true);
            setMsg(`Hata: ${err.message}`);
            setProgress(0);
        },
    });

    const selectFile = useCallback((f) => {
        if (!f) return;
        if (f.size > MAX_BYTES) {
            setIsError(true);
            setMsg("Hata: Dosya boyutu en fazla 10 MB olabilir.");
            return;
        }
        setMsg("");
        setIsError(false);
        setFile(f);
    }, []);

    const pickFile = () => {
        if (!mutation.isPending) inputRef.current?.click();
    };

    const onDrop = useCallback((e) => {
        e.preventDefault();
        e.stopPropagation();
        setDrag(false);
        const f = e.dataTransfer?.files?.[0];
        if (f) selectFile(f);
    }, [selectFile]);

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
        const i = Math.min(Math.floor(Math.log(Math.max(b, 1)) / Math.log(1024)), units.length - 1);
        return `${(b / Math.pow(1024, i)).toFixed(1)} ${units[i]}`;
    };

    const busy = mutation.isPending;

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
                        <div className="dz-sub">Dosyanızı buraya bırakın ya da tıklayın (maks. 10 MB)</div>
                    </>
                ) : (
                    <div className="preview">
                        {previewUrl && <img src={previewUrl} alt={file.name} />}
                        <div className="meta">
                            <div className="name" title={file.name}>{file.name}</div>
                            <div className="size">{formatBytes(file.size)}</div>
                        </div>
                    </div>
                )}
                <input
                    ref={inputRef}
                    type="file"
                    accept="image/jpeg,image/png,image/gif,image/bmp,image/webp"
                    onChange={(e) => selectFile(e.target.files?.[0] ?? null)}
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
                <button
                    className="btn ghost"
                    onClick={() => {
                        setFile(null);
                        setMsg("");
                        if (inputRef.current) inputRef.current.value = "";
                    }}
                    disabled={busy || !file}
                >
                    Temizle
                </button>
                <button
                    className="btn primary"
                    onClick={() => file && mutation.mutate(file)}
                    disabled={busy || !file}
                >
                    {busy ? "Yükleniyor…" : "Yükle"}
                </button>
            </div>

            {msg && <div className={`msg ${isError ? "err" : "ok"}`}>{msg}</div>}
        </div>
    );
}
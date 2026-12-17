import { useEffect, useMemo, useState } from "react";
import { searchPhotos as apiSearch, deletePhoto } from "../api";
import Upload from "./Upload";

const PAGE_SIZE = 12;

// // Fallback: api/search fonksiyonun yoksa bunu aç
// async function apiSearch(q = "") {
//   const url = q ? `/api/Photos/search?q=${encodeURIComponent(q)}` : "/api/Photos/search";
//   const res = await fetch(url);
//   if (!res.ok) throw new Error(await res.text());
//   return res.json();
// }

const idOf = (p) => p.id ?? p.Id;
const pathOf = (p) => (p.filePath ?? p.FilePath ?? "");
const tagsOf = (p) =>
    Array.isArray(p.tags) ? p.tags : Array.isArray(p.Tags) ? p.Tags : [];

export default function Gallery() {
    const [q, setQ] = useState("");
    const [all, setAll] = useState([]);
    const [page, setPage] = useState(1);
    const [busy, setBusy] = useState(false);
    const [err, setErr] = useState("");

    const visible = useMemo(
        () => all.slice(0, PAGE_SIZE * page),
        [all, page]
    );
    const hasMore = visible.length < all.length;

    const load = async (term = "") => {
        setBusy(true);
        setErr("");
        try {
            const data = await apiSearch(term);
            setAll(data);
            setPage(1);
        } catch (e) {
            setErr(e?.message || "Bir hata oluştu");
        } finally {
            setBusy(false);
        }
    };

    useEffect(() => {
        load("");
    }, []);
    const handleDelete = async (photoId) => {
        const ok = window.confirm("Bu fotoğrafı silmek istediğine emin misin?");
        if (!ok) return;

        // optimistic UI: önce listeden kaldır
        const prev = all;
        const next = prev.filter((p) => idOf(p) !== photoId);
        setAll(next);

        try {
            await deletePhoto(photoId);
            // başarılı: hiçbir şey yapmaya gerek yok
        } catch (e) {
            // hata: geri al
            setAll(prev);
            alert("Silme hatası: " + (e?.message || "bilinmeyen hata"));
        }
    };
    return (
        <section className="page">
            {/* Üst bar */}
            <div className="topbar">
                <div className="brand">
                    <div className="logo">PT</div>
                    <div className="title">Filtreleme</div>
                </div>

                <div className="searchbox">
                    <input
                        value={q}
                        onChange={(e) => setQ(e.target.value)}
                        onKeyDown={(e) => e.key === "Enter" && load(q)}
                        placeholder="Etiket ara (cat, car, beach...)"
                    />
                    <button onClick={() => load(q)} disabled={busy}>
                        {busy ? "Aranıyor…" : "Ara"}
                    </button>
                    <button
                        className="ghost"
                        onClick={() => {
                            setQ("");
                            load("");
                        }}
                        disabled={busy}
                    >
                        Temizle
                    </button>
                </div>
            </div>

            {err && <div className="alert error">Hata: {err}</div>}
            {busy && <div className="alert">Yükleniyor…</div>}

            {/* Galeri */}
            <div className="gallery">
                {visible.map((p) => {
                    const fp = pathOf(p);
                    const src = fp.startsWith("/uploads") ? fp : `/uploads/${fp}`;
                    const tags = tagsOf(p);

                    return (
                        <div key={idOf(p)} className="photo-card">
                            <div className="thumb">
                                <img src={src} alt="" loading="lazy" />
                                <button
                                    className="del-btn"
                                    title="Sil"
                                    onClick={() => handleDelete(idOf(p))}
                                >
                                   ✕
                                </button>
                            </div>
                            <div className="photo-info">
                                <div className="path" title={fp}>
                                    {fp.split("/").pop()}
                                </div>
                                <div className="tags">
                                    {tags.length ? (
                                        tags.map((t, i) => (
                                            <span key={i} className="tag">
                                                {t}
                                            </span>
                                        ))
                                    ) : (
                                        <span className="tag muted">(etiket yok)</span>
                                    )}
                                </div>
                            </div>
                        </div>
                    );
                })}

                {/* İlk yüklemede boşsa basit iskeletler */}
                {!busy && visible.length === 0 && (
                    <div className="empty">Gösterilecek görsel yok.</div>
                )}
            </div>

            {/* Daha Fazla */}
            {hasMore && (
                <div className="more">
                    <button onClick={() => setPage((p) => p + 1)}>Daha Fazla Yükle</button>
                </div>
            )}
        </section>
    );
}

import { useMemo, useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { searchPhotos, deletePhoto } from "../api";

const PAGE_SIZE = 12;

const idOf = (p) => p.id ?? p.Id;
const pathOf = (p) => p.filePath ?? p.FilePath ?? "";
const tagsOf = (p) =>
    Array.isArray(p.tags) ? p.tags : Array.isArray(p.Tags) ? p.Tags : [];

export default function Gallery() {
    const [inputTerm, setInputTerm] = useState("");
    const [activeQuery, setActiveQuery] = useState("");
    const [page, setPage] = useState(1);
    const queryClient = useQueryClient();

    const { data: all = [], isLoading, isFetching, error } = useQuery({
        queryKey: ["photos", activeQuery],
        queryFn: () => searchPhotos(activeQuery),
    });

    const deleteMutation = useMutation({
        mutationFn: deletePhoto,
        onMutate: async (photoId) => {
            await queryClient.cancelQueries({ queryKey: ["photos", activeQuery] });
            const previous = queryClient.getQueryData(["photos", activeQuery]);
            queryClient.setQueryData(["photos", activeQuery], (old = []) =>
                old.filter((p) => idOf(p) !== photoId)
            );
            return { previous };
        },
        onError: (err, _id, context) => {
            if (context?.previous) {
                queryClient.setQueryData(["photos", activeQuery], context.previous);
            }
            alert("Silme hatası: " + (err?.message || "bilinmeyen hata"));
        },
        onSettled: () => {
            queryClient.invalidateQueries({ queryKey: ["photos"] });
        },
    });

    const visible = useMemo(() => all.slice(0, PAGE_SIZE * page), [all, page]);
    const hasMore = visible.length < all.length;

    const applySearch = (term) => {
        setInputTerm(term);
        setActiveQuery(term.trim());
        setPage(1);
    };

    const handleDelete = (photoId) => {
        if (!window.confirm("Bu fotoğrafı silmek istediğine emin misin?")) return;
        deleteMutation.mutate(photoId);
    };

    return (
        <section className="page">
            <div className="topbar">
                <div className="brand">
                    <div className="logo">PT</div>
                    <div className="title">Filtreleme</div>
                </div>

                <div className="searchbox">
                    <input
                        value={inputTerm}
                        onChange={(e) => setInputTerm(e.target.value)}
                        onKeyDown={(e) => e.key === "Enter" && applySearch(inputTerm)}
                        placeholder="Etiket ara (cat, car, beach...)"
                    />
                    <button onClick={() => applySearch(inputTerm)} disabled={isFetching}>
                        {isFetching ? "Aranıyor…" : "Ara"}
                    </button>
                    <button
                        className="ghost"
                        onClick={() => applySearch("")}
                        disabled={isFetching && !activeQuery}
                    >
                        Temizle
                    </button>
                </div>
            </div>

            {error && <div className="alert error">Hata: {error.message}</div>}
            {isLoading && <div className="alert">Yükleniyor…</div>}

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
                                            <span
                                                key={i}
                                                className="tag"
                                                role="button"
                                                tabIndex={0}
                                                title={`"${t}" etiketiyle filtrele`}
                                                style={{ cursor: "pointer" }}
                                                onClick={() => applySearch(t)}
                                                onKeyDown={(e) => e.key === "Enter" && applySearch(t)}
                                            >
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

                {!isLoading && visible.length === 0 && (
                    <div className="empty">Gösterilecek görsel yok.</div>
                )}
            </div>

            {hasMore && (
                <div className="more">
                    <button onClick={() => setPage((p) => p + 1)}>Daha Fazla Yükle</button>
                </div>
            )}
        </section>
    );
}
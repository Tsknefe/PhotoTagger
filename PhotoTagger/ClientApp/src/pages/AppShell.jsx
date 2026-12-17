import Upload from "../components/Upload";
import Gallery from "../components/Gallery";

export default function AppShell() {
    return (
        <div className="page">
            <div className="topbar">
                <div className="brand">
                    <div className="logo">PT</div>
                    <div className="title">Fotoğraf Etiketleme</div>
                </div>
            </div>

            {/* Yükleme kutusu */}
            <Upload onUploaded={() => { /* Gallery kendi içinde yenilenecekse boş bırak */ }} />

            {/* Galeri */}
            <Gallery />
        </div>
    );
}

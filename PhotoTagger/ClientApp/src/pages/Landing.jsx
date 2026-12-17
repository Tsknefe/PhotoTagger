import { Link } from "react-router-dom";
import "./landing.css";

export default function Landing() {
    return (
        <div className="landing">
            <nav className="nav">
                <div className="brand">
                    <div className="logo">PT</div>
                    <div className="title">Fotoğraf etiketleme</div>
                </div>
                <div className="actions">
                    <Link to="/app" className="btn primary">Uygulamaya Gir</Link>
                </div>
            </nav>

            <section className="hero">
                <div className="hero-content">
                    <h1>Fotoğraflarını Yükle ve <span>AI sayesinde</span> Etiketle</h1>
                    <p>
                        Fotoğraflarını yükle ve akıllı etiketleme sayesinde onları ara bul ve yönet.
                    </p>
                    <div className="cta">
                        <Link to="/app" className="btn primary">Hemen Başla</Link>
                        <a className="btn ghost" href="https://localhost:5080/swagger" target="_blank" rel="noreferrer">
                            Sonra eklenecek
                        </a>
                    </div>
                </div>
            </section>

            <footer className="foot">
                <span>© {new Date().getFullYear()} Efe Taşkıran</span>
            </footer>
        </div>
    );
}

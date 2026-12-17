import { Routes, Route, Navigate } from "react-router-dom";
import "./App.css";
import Landing from "./pages/Landing";
import AppShell from "./pages/AppShell";
import Gallery from "./components/Gallery";
export default function App() {
    return (
        <Routes>
            <Route path="/" element={<Landing />} />
            <Route path="/app" element={<AppShell />} />
            {/* bilinmeyen yollar için ana sayfaya */}
            <Route path="*" element={<Navigate to="/" replace />} />
        </Routes>
    );
}

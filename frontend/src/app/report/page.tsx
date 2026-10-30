"use client";
import { useEffect, useState } from "react";
import { useRouter } from "next/navigation";
import { api, CATEGORY_VI } from "@/lib/api";

export default function Report() {
  const router = useRouter();
  const [rooms, setRooms] = useState<any[]>([]);
  const [roomId, setRoomId] = useState("");
  const [lockedRoom, setLockedRoom] = useState<any>(null);
  const [category, setCategory] = useState("Other");
  const [description, setDescription] = useState("");
  const [file, setFile] = useState<File | null>(null);
  const [preview, setPreview] = useState("");
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState("");

  useEffect(() => {
    const qr = new URLSearchParams(window.location.search).get("room");
    if (qr) {
      api(`/api/rooms/by-qr/${qr}`).then(async (r) => {
        if (r.ok) {
          const room = await r.json();
          setLockedRoom(room);
          setRoomId(String(room.id));
        }
      });
    }
    api("/api/rooms").then((r) => r.json()).then((d) => {
      setRooms(d);
      if (!qr && d.length) setRoomId(String(d[0].id));
    });
  }, []);

  function pick(f: File | null) {
    setFile(f);
    setPreview(f ? URL.createObjectURL(f) : "");
  }

  async function submit(e: React.FormEvent) {
    e.preventDefault();
    setError("");
    if (!roomId) return setError("Hãy chọn phòng");
    setBusy(true);
    const fd = new FormData();
    fd.append("roomId", roomId);
    fd.append("category", category);
    fd.append("description", description);
    if (file) fd.append("image", file);
    const res = await api("/api/incidents", { method: "POST", body: fd });
    setBusy(false);
    if (res.ok) router.push("/incidents");
    else setError("Gửi thất bại, thử lại");
  }

  return (
    <main className="max-w-md mx-auto p-4">
      <h1 className="text-xl font-bold mb-4">Báo sự cố</h1>
      <form onSubmit={submit} className="bg-white border rounded-lg p-4 space-y-3">
        {lockedRoom ? (
          <div className="bg-green-50 border border-green-200 rounded p-2 text-sm">
            Vị trí (từ mã QR): <b>{lockedRoom.building} - {lockedRoom.name}</b>
          </div>
        ) : (
          <label className="block text-sm">Vị trí
            <select className="mt-1 w-full border rounded p-2" value={roomId} onChange={(e) => setRoomId(e.target.value)}>
              {rooms.map((r) => <option key={r.id} value={r.id}>{r.building} - {r.name}</option>)}
            </select>
          </label>
        )}
        <label className="block text-sm">Loại sự cố
          <select className="mt-1 w-full border rounded p-2" value={category} onChange={(e) => setCategory(e.target.value)}>
            {Object.entries(CATEGORY_VI).map(([k, v]) => <option key={k} value={k}>{v}</option>)}
          </select>
        </label>
        <label className="block text-sm">Mô tả ngắn
          <textarea className="mt-1 w-full border rounded p-2" rows={3} value={description} onChange={(e) => setDescription(e.target.value)} />
        </label>
        <label className="block text-sm">Ảnh sự cố
          <input className="mt-1 block w-full" type="file" accept="image/*" capture="environment" onChange={(e) => pick(e.target.files?.[0] ?? null)} />
        </label>
        {preview && <img src={preview} alt="Xem trước" className="w-full max-h-64 object-contain rounded border" />}
        {error && <p className="text-red-600 text-sm">{error}</p>}
        <button disabled={busy} className="w-full bg-blue-600 text-white rounded p-2 disabled:opacity-50">
          {busy ? "Đang gửi..." : "Gửi báo cáo"}
        </button>
      </form>
    </main>
  );
}

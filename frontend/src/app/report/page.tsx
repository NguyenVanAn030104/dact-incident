"use client";
import { useEffect, useState } from "react";
import { useRouter } from "next/navigation";
import { api } from "@/lib/api";

const categories = ["WaterLeak", "Electrical", "Furniture", "Sanitation", "DoorLock", "WallCeiling", "FireSmoke", "Other"];

export default function Report() {
  const router = useRouter();
  const [rooms, setRooms] = useState<any[]>([]);
  const [roomId, setRoomId] = useState("");
  const [category, setCategory] = useState("Other");
  const [description, setDescription] = useState("");
  const [file, setFile] = useState<File | null>(null);
  const [busy, setBusy] = useState(false);

  useEffect(() => {
    api("/api/rooms").then((r) => r.json()).then((d) => {
      setRooms(d);
      if (d.length) setRoomId(String(d[0].id));
    });
  }, []);

  async function submit(e: React.FormEvent) {
    e.preventDefault();
    setBusy(true);
    const fd = new FormData();
    fd.append("roomId", roomId);
    fd.append("category", category);
    fd.append("description", description);
    if (file) fd.append("image", file);
    const res = await api("/api/incidents", { method: "POST", body: fd });
    setBusy(false);
    if (res.ok) router.push("/incidents");
    else alert("Gửi thất bại");
  }

  return (
    <main className="max-w-md mx-auto p-4 text-black">
      <h1 className="text-xl font-bold mb-4">Báo sự cố</h1>
      <form onSubmit={submit} className="space-y-3">
        <select className="w-full border rounded p-2" value={roomId} onChange={(e) => setRoomId(e.target.value)}>
          {rooms.map((r) => <option key={r.id} value={r.id}>{r.building} - {r.name}</option>)}
        </select>
        <select className="w-full border rounded p-2" value={category} onChange={(e) => setCategory(e.target.value)}>
          {categories.map((c) => <option key={c}>{c}</option>)}
        </select>
        <textarea className="w-full border rounded p-2" rows={3} placeholder="Mô tả ngắn" value={description} onChange={(e) => setDescription(e.target.value)} />
        <input type="file" accept="image/*" capture="environment" onChange={(e) => setFile(e.target.files?.[0] ?? null)} />
        <button disabled={busy} className="w-full bg-blue-600 text-white rounded p-2">{busy ? "Đang gửi..." : "Gửi báo cáo"}</button>
      </form>
    </main>
  );
}

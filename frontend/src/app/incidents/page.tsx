"use client";
import { useEffect, useState } from "react";
import Link from "next/link";
import { api, getUser, NEXT_STATUS, STATUS_VI, STATUS_COLOR, CATEGORY_VI, SEVERITY_VI } from "@/lib/api";

export default function Incidents() {
  const [items, setItems] = useState<any[]>([]);
  const [role, setRole] = useState("");
  const [filter, setFilter] = useState("");
  const [loading, setLoading] = useState(true);

  async function load() {
    const res = await api("/api/incidents");
    if (res.ok) setItems(await res.json());
    setLoading(false);
  }
  useEffect(() => { setRole(getUser()?.role ?? ""); load(); }, []);

  async function change(id: number, toStatus: string) {
    await api(`/api/incidents/${id}/status`, { method: "POST", body: JSON.stringify({ toStatus }) });
    load();
  }

  const canChange = ["Staff", "Dispatcher", "Admin"].includes(role);
  const shown = filter ? items.filter((i) => i.status === filter) : items;

  return (
    <main className="max-w-3xl mx-auto p-4">
      <div className="flex flex-wrap justify-between items-center gap-2 mb-4">
        <h1 className="text-xl font-bold">Danh sách sự cố ({shown.length})</h1>
        <div className="flex gap-2">
          <select className="border rounded px-2 py-1 bg-white" value={filter} onChange={(e) => setFilter(e.target.value)}>
            <option value="">Tất cả trạng thái</option>
            {Object.entries(STATUS_VI).map(([k, v]) => <option key={k} value={k}>{v}</option>)}
          </select>
          <Link href="/report" className="bg-blue-600 text-white rounded px-3 py-1.5">+ Báo sự cố</Link>
        </div>
      </div>

      <div className="space-y-3">
        {shown.map((i) => (
          <div key={i.id} className="bg-white border rounded-lg p-3">
            <div className="flex justify-between items-start gap-2">
              <Link href={`/incidents/${i.id}`} className="font-semibold hover:underline">
                #{i.id} · {i.room}
              </Link>
              <span className={`text-xs px-2 py-1 rounded-full ${STATUS_COLOR[i.status] ?? "bg-gray-100"}`}>
                {STATUS_VI[i.status] ?? i.status}
              </span>
            </div>
            <p className="text-sm text-gray-600 mt-1">
              {CATEGORY_VI[i.category] ?? i.category} · {SEVERITY_VI[i.severity] ?? i.severity}
              {i.description ? ` · ${i.description}` : ""}
            </p>
            <p className="text-xs text-gray-400 mt-1">{new Date(i.createdAt).toLocaleString("vi-VN")}</p>
            {canChange && (NEXT_STATUS[i.status] ?? []).map((s) => (
              <button key={s} onClick={() => change(i.id, s)} className="mt-2 mr-2 text-sm border rounded px-2 py-1 hover:bg-gray-50">
                → {STATUS_VI[s]}
              </button>
            ))}
          </div>
        ))}
        {!loading && shown.length === 0 && <p className="text-gray-500">Chưa có sự cố nào.</p>}
      </div>
    </main>
  );
}

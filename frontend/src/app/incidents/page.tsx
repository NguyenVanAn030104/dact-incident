"use client";
import { useEffect, useState } from "react";
import Link from "next/link";
import { api, getUser } from "@/lib/api";

const next: Record<string, string[]> = {
  New: ["InProgress"], Classified: ["InProgress"], Assigned: ["InProgress"],
  InProgress: ["WaitingConfirmation"], WaitingConfirmation: ["Closed", "Reopened"], Reopened: ["InProgress"],
};

export default function Incidents() {
  const [items, setItems] = useState<any[]>([]);
  const [role, setRole] = useState("");

  async function load() {
    const res = await api("/api/incidents");
    if (res.ok) setItems(await res.json());
  }
  useEffect(() => { setRole(getUser()?.role ?? ""); load(); }, []);

  async function change(id: number, toStatus: string) {
    await api(`/api/incidents/${id}/status`, { method: "POST", body: JSON.stringify({ toStatus }) });
    load();
  }
  const canChange = ["Staff", "Dispatcher", "Admin"].includes(role);

  return (
    <main className="max-w-3xl mx-auto p-4 text-black">
      <div className="flex justify-between items-center mb-4">
        <h1 className="text-xl font-bold">Danh sách sự cố</h1>
        <Link href="/report" className="bg-blue-600 text-white rounded px-3 py-2">+ Báo sự cố</Link>
      </div>
      <div className="space-y-3">
        {items.map((i) => (
          <div key={i.id} className="border rounded-lg p-3 bg-white">
            <div className="flex justify-between">
              <b>#{i.id} · {i.room}</b>
              <span className="text-sm px-2 py-0.5 rounded bg-gray-100">{i.status}</span>
            </div>
            <p className="text-sm text-gray-600">{i.category} · {i.severity} · {i.description}</p>
            {canChange && (next[i.status] ?? []).map((s) => (
              <button key={s} onClick={() => change(i.id, s)} className="mt-2 mr-2 text-sm border rounded px-2 py-1">→ {s}</button>
            ))}
          </div>
        ))}
        {items.length === 0 && <p className="text-gray-500">Chưa có sự cố nào.</p>}
      </div>
    </main>
  );
}

"use client";
import { useEffect, useState } from "react";
import Link from "next/link";
import { api, STATUS_VI, CATEGORY_VI, SEVERITY_VI } from "@/lib/api";

function Bars({ data, labels }: { data: Record<string, number>; labels: Record<string, string> }) {
  const entries = Object.entries(data);
  const max = Math.max(1, ...entries.map(([, v]) => v));
  if (entries.length === 0) return <p className="text-sm text-gray-500">Chưa có dữ liệu.</p>;
  return (
    <div className="space-y-2">
      {entries.map(([k, v]) => (
        <div key={k} className="text-sm">
          <div className="flex justify-between"><span>{labels[k] ?? k}</span><b>{v}</b></div>
          <div className="h-2 bg-gray-100 rounded"><div className="h-2 bg-blue-600 rounded" style={{ width: `${(v / max) * 100}%` }} /></div>
        </div>
      ))}
    </div>
  );
}

export default function Dashboard() {
  const [s, setS] = useState<any>(null);
  const [review, setReview] = useState<any[]>([]);
  const [error, setError] = useState("");

  useEffect(() => {
    api("/api/stats").then(async (r) => {
      if (r.status === 403) return setError("Chỉ điều phối viên hoặc quản trị mới xem được thống kê.");
      if (r.ok) setS(await r.json());
    });
    api("/api/stats/review").then(async (r) => { if (r.ok) setReview(await r.json()); });
  }, []);

  if (error) return <main className="max-w-3xl mx-auto p-4 text-red-600">{error}</main>;
  if (!s) return <main className="max-w-3xl mx-auto p-4 text-gray-500">Đang tải...</main>;

  const rate = s.total ? Math.round((s.closed / s.total) * 100) : 0;
  const maxDay = Math.max(1, ...s.last7Days.map((d: any) => d.count));

  return (
    <main className="max-w-3xl mx-auto p-4 space-y-4">
      <h1 className="text-xl font-bold">Thống kê vận hành</h1>

      <div className="grid grid-cols-3 gap-3">
        <div className="bg-white border rounded-lg p-3"><div className="text-xs text-gray-500">Tổng sự cố</div><div className="text-2xl font-bold">{s.total}</div></div>
        <div className="bg-white border rounded-lg p-3"><div className="text-xs text-gray-500">Đã đóng</div><div className="text-2xl font-bold">{s.closed} <span className="text-sm text-gray-500">({rate}%)</span></div></div>
        <div className="bg-white border rounded-lg p-3"><div className="text-xs text-gray-500">TB xử lý (phút)</div><div className="text-2xl font-bold">{s.avgResolveMinutes ?? "—"}</div></div>
      </div>

      <div className="bg-white border rounded-lg p-4">
        <h2 className="font-semibold mb-2">Cần xem xét ({review.length})</h2>
        {review.length === 0 && <p className="text-sm text-gray-500">Không có sự cố nào cần xem xét.</p>}
        <div className="space-y-2">
          {review.map((i) => (
            <Link key={i.id} href={`/incidents/${i.id}`} className="block border rounded p-3 hover:bg-gray-50">
              <div className="flex justify-between gap-2">
                <b>#{i.id} · {i.room}</b>
                <span className="text-xs text-gray-500">{STATUS_VI[i.status] ?? i.status}</span>
              </div>
              <div className="text-sm text-gray-600">
                {CATEGORY_VI[i.category] ?? i.category} · {SEVERITY_VI[i.severity] ?? i.severity}
                {i.assignedTo ? ` · ${i.assignedTo}` : " · chưa giao"}
              </div>
              <div className="flex flex-wrap gap-1 mt-1">
                {i.flags.map((f: string) => (
                  <span key={f} className={`text-xs px-2 py-0.5 rounded-full ${f.startsWith("Khẩn") ? "bg-red-100 text-red-700" : f.startsWith("AI") ? "bg-amber-100 text-amber-700" : "bg-orange-100 text-orange-700"}`}>{f}</span>
                ))}
              </div>
              {i.aiReason && <div className="text-xs text-gray-500 mt-1">{i.aiReason}</div>}
            </Link>
          ))}
        </div>
      </div>

      <div className="grid sm:grid-cols-2 gap-3">
        <div className="bg-white border rounded-lg p-4"><h2 className="font-semibold mb-2">Theo trạng thái</h2><Bars data={s.byStatus} labels={STATUS_VI} /></div>
        <div className="bg-white border rounded-lg p-4"><h2 className="font-semibold mb-2">Theo loại sự cố</h2><Bars data={s.byCategory} labels={CATEGORY_VI} /></div>
      </div>

      <div className="bg-white border rounded-lg p-4">
        <h2 className="font-semibold mb-3">7 ngày gần nhất</h2>
        <div className="flex items-end gap-2 h-28">
          {s.last7Days.map((d: any) => (
            <div key={d.date} className="flex-1 flex flex-col items-center justify-end h-full">
              <span className="text-xs">{d.count}</span>
              <div className="w-full bg-blue-600 rounded-t" style={{ height: `${(d.count / maxDay) * 80}%`, minHeight: 2 }} />
              <span className="text-[10px] text-gray-500 mt-1">{d.date}</span>
            </div>
          ))}
        </div>
      </div>

      <div className="bg-white border rounded-lg p-4">
        <h2 className="font-semibold mb-2">Tải công việc của nhân viên</h2>
        <table className="w-full text-sm">
          <thead><tr className="text-left text-gray-500"><th className="py-1">Nhân viên</th><th>Bộ phận</th><th>Đang mở</th><th>Tổng</th></tr></thead>
          <tbody>
            {s.workload.map((w: any) => (
              <tr key={w.fullName} className="border-t"><td className="py-1">{w.fullName}</td><td>{w.dept ?? "—"}</td><td>{w.open}</td><td>{w.total}</td></tr>
            ))}
          </tbody>
        </table>
      </div>
    </main>
  );
}
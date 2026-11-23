"use client";
import { useEffect, useState } from "react";
import { useParams } from "next/navigation";
import Link from "next/link";
import { api, getUser, imgUrl, allowedNext, STATUS_VI, STATUS_COLOR, CATEGORY_VI, SEVERITY_VI } from "@/lib/api";

export default function IncidentDetail() {
  const { id } = useParams<{ id: string }>();
  const [item, setItem] = useState<any>(null);
  const [error, setError] = useState("");
  const [role, setRole] = useState("");
  const [note, setNote] = useState("");

  async function load() {
    const res = await api(`/api/incidents/${id}`);
    if (res.status === 404) return setError("Không tìm thấy sự cố");
    if (res.status === 403) return setError("Bạn không có quyền xem sự cố này");
    if (res.ok) setItem(await res.json());
  }
  useEffect(() => { setRole(getUser()?.role ?? ""); load(); }, [id]);

  async function change(toStatus: string) {
    await api(`/api/incidents/${id}/status`, { method: "POST", body: JSON.stringify({ toStatus, note: note || null }) });
    setNote("");
    load();
  }

  if (error) return <main className="max-w-3xl mx-auto p-4"><p className="text-red-600">{error}</p><Link href="/incidents" className="underline">← Quay lại</Link></main>;
  if (!item) return <main className="max-w-3xl mx-auto p-4 text-gray-500">Đang tải...</main>;

  const next = allowedNext(role, item.status);

  return (
    <main className="max-w-3xl mx-auto p-4 space-y-4">
      <Link href="/incidents" className="text-sm text-blue-700 hover:underline">← Danh sách</Link>

      <div className="bg-white border rounded-lg p-4">
        <div className="flex justify-between items-start gap-2">
          <h1 className="text-lg font-bold">Sự cố #{item.id} · {item.room}</h1>
          <span className={`text-xs px-2 py-1 rounded-full ${STATUS_COLOR[item.status] ?? "bg-gray-100"}`}>
            {STATUS_VI[item.status] ?? item.status}
          </span>
        </div>
        <dl className="mt-3 grid grid-cols-2 gap-2 text-sm">
          <div><dt className="text-gray-500">Loại</dt><dd>{CATEGORY_VI[item.category] ?? item.category}</dd></div>
          <div><dt className="text-gray-500">Mức độ</dt><dd>{SEVERITY_VI[item.severity] ?? item.severity}</dd></div>
          <div><dt className="text-gray-500">Phụ trách</dt><dd>{item.assignedTo ?? "Chưa phân công"}</dd></div>
          <div><dt className="text-gray-500">Thời gian báo</dt><dd>{new Date(item.createdAt).toLocaleString("vi-VN")}</dd></div>
          <div className="col-span-2"><dt className="text-gray-500">Mô tả</dt><dd>{item.description || "(không có)"}</dd></div>
        </dl>
      </div>

      <div className="bg-white border rounded-lg p-4">
        <h2 className="font-semibold mb-2">Phân tích AI</h2>
        {item.aiStatus === "Done" ? (
          <div className="text-sm space-y-1">
            <div>Loại AI nhận ra: <b>{CATEGORY_VI[item.aiCategory] ?? item.aiCategory}</b> · tin cậy <b>{Math.round((item.aiConfidence ?? 0) * 100)}%</b></div>
            <div>
              Đối chiếu với báo cáo:{" "}
              {item.aiMatch === true && <span className="text-green-700 font-semibold">Khớp</span>}
              {item.aiMatch === false && <span className="text-red-700 font-semibold">KHÔNG khớp</span>}
              {item.aiMatch == null && <span className="text-gray-500">Chưa rõ</span>}
            </div>
            {item.aiReason && <div className="text-gray-700">{item.aiReason}</div>}
          </div>
        ) : item.aiStatus === "Failed" ? (
          <p className="text-sm text-amber-700">AI lỗi, cần xem thủ công.</p>
        ) : (
          <p className="text-sm text-gray-500">Chưa phân tích.</p>
        )}
      </div>

      <div className="bg-white border rounded-lg p-4">
        <h2 className="font-semibold mb-2">Ảnh ({item.images.length})</h2>
        {item.images.length === 0 && <p className="text-sm text-gray-500">Chưa có ảnh.</p>}
        <div className="grid grid-cols-2 sm:grid-cols-3 gap-2">
          {item.images.map((f: string) => (
            <a key={f} href={imgUrl(f)} target="_blank" rel="noreferrer">
              <img src={imgUrl(f)} alt="Ảnh sự cố" className="w-full h-32 object-cover rounded border" />
            </a>
          ))}
        </div>
      </div>

      {next.length > 0 && (
        <div className="bg-white border rounded-lg p-4 space-y-2">
          <h2 className="font-semibold">Cập nhật trạng thái</h2>
          <input className="w-full border rounded p-2 text-sm" placeholder="Ghi chú (không bắt buộc)" value={note} onChange={(e) => setNote(e.target.value)} />
          <div className="flex gap-2 flex-wrap">
            {next.map((s) => (
              <button key={s} onClick={() => change(s)} className="bg-blue-600 text-white rounded px-3 py-1.5 text-sm">
                → {STATUS_VI[s]}
              </button>
            ))}
          </div>
        </div>
      )}

      <div className="bg-white border rounded-lg p-4">
        <h2 className="font-semibold mb-2">Lịch sử xử lý</h2>
        <ol className="space-y-2 border-l-2 pl-4">
          {item.history.map((h: any, idx: number) => (
            <li key={idx} className="text-sm">
              <div><b>{STATUS_VI[h.from] ?? h.from}</b> → <b>{STATUS_VI[h.to] ?? h.to}</b></div>
              <div className="text-xs text-gray-500">{new Date(h.changedAt).toLocaleString("vi-VN")}</div>
              {h.note && <div className="text-gray-700">{h.note}</div>}
            </li>
          ))}
        </ol>
      </div>
    </main>
  );
}
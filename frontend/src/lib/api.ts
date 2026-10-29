export const API = process.env.NEXT_PUBLIC_API_URL ?? "http://localhost:5014";

export function getUser(): { fullName: string; role: string } | null {
  if (typeof window === "undefined") return null;
  const u = localStorage.getItem("user");
  return u ? JSON.parse(u) : null;
}

export async function api(path: string, options: RequestInit = {}) {
  const token = typeof window !== "undefined" ? localStorage.getItem("token") : null;
  const headers: Record<string, string> = { ...(options.headers as Record<string, string>) };
  if (token) headers["Authorization"] = `Bearer ${token}`;
  if (options.body && !(options.body instanceof FormData)) headers["Content-Type"] = "application/json";
  const res = await fetch(`${API}${path}`, { ...options, headers });
  if (res.status === 401 && typeof window !== "undefined") {
    localStorage.clear();
    window.location.href = "/login";
  }
  return res;
}

export const imgUrl = (file: string) => `${API}/uploads/${file}`;

export const STATUS_VI: Record<string, string> = {
  New: "Mới",
  Classified: "Đã phân loại",
  Assigned: "Đã giao",
  InProgress: "Đang xử lý",
  WaitingConfirmation: "Chờ xác nhận",
  Closed: "Đã đóng",
  Reopened: "Mở lại",
};

export const STATUS_COLOR: Record<string, string> = {
  New: "bg-blue-100 text-blue-700",
  Classified: "bg-indigo-100 text-indigo-700",
  Assigned: "bg-purple-100 text-purple-700",
  InProgress: "bg-amber-100 text-amber-700",
  WaitingConfirmation: "bg-cyan-100 text-cyan-700",
  Closed: "bg-green-100 text-green-700",
  Reopened: "bg-red-100 text-red-700",
};

export const CATEGORY_VI: Record<string, string> = {
  WaterLeak: "Rò rỉ nước",
  Electrical: "Điện",
  Furniture: "Bàn ghế / thiết bị",
  Sanitation: "Vệ sinh",
  DoorLock: "Cửa / khóa",
  WallCeiling: "Tường / trần",
  FireSmoke: "Cháy / khói",
  Other: "Khác",
};

export const SEVERITY_VI: Record<string, string> = {
  Low: "Thấp",
  Medium: "Trung bình",
  High: "Cao",
  Critical: "Khẩn cấp",
};

export const ROLE_VI: Record<string, string> = {
  Reporter: "Người báo",
  Staff: "Nhân viên",
  Dispatcher: "Điều phối",
  Admin: "Quản trị",
};

export const NEXT_STATUS: Record<string, string[]> = {
  New: ["InProgress"],
  Classified: ["InProgress"],
  Assigned: ["InProgress"],
  InProgress: ["WaitingConfirmation"],
  WaitingConfirmation: ["Closed", "Reopened"],
  Reopened: ["InProgress"],
};

export function allowedNext(role: string, status: string): string[] {
  if (role === "Reporter") {
    return status === "WaitingConfirmation" ? ["Closed", "Reopened"] : [];
  }
  const staff: Record<string, string[]> = {
    New: ["InProgress"],
    Classified: ["InProgress"],
    Assigned: ["InProgress"],
    InProgress: ["WaitingConfirmation"],
    Reopened: ["InProgress"],
  };
  const list = [...(staff[status] ?? [])];
  if ((role === "Dispatcher" || role === "Admin") && status !== "Closed" && !list.includes("Closed")) {
    list.push("Closed");
  }
  return list;
}

"use client";
import Link from "next/link";
import { usePathname, useRouter } from "next/navigation";
import { useEffect, useState } from "react";
import { getUser, ROLE_VI } from "@/lib/api";

export default function Navbar() {
  const path = usePathname();
  const router = useRouter();
  const [user, setUser] = useState<{ fullName: string; role: string } | null>(null);

  useEffect(() => {
    if (path === "/login") return;
    if (!localStorage.getItem("token")) {
      router.replace("/login");
      return;
    }
    setUser(getUser());
  }, [path, router]);

  function logout() {
    localStorage.clear();
    router.replace("/login");
  }

  if (path === "/login") return null;
  const isManager = user?.role === "Dispatcher" || user?.role === "Admin";

  return (
    <header className="bg-white border-b">
      <div className="max-w-3xl mx-auto px-4 h-14 flex items-center justify-between">
        <div className="flex items-center gap-4">
          <Link href="/incidents" className="font-bold text-blue-700">Sự cố DAU</Link>
          <Link href="/incidents" className="text-sm text-gray-600 hover:text-black">Danh sách</Link>
          <Link href="/report" className="text-sm text-gray-600 hover:text-black">Báo sự cố</Link>
          {isManager && <Link href="/dashboard" className="text-sm text-gray-600 hover:text-black">Thống kê</Link>}
        </div>
        <div className="flex items-center gap-3 text-sm">
          {user && (
            <span className="text-gray-600">
              {user.fullName} <span className="text-xs bg-gray-100 rounded px-1.5 py-0.5">{ROLE_VI[user.role] ?? user.role}</span>
            </span>
          )}
          <button onClick={logout} className="border rounded px-2 py-1 hover:bg-gray-50">Đăng xuất</button>
        </div>
      </div>
    </header>
  );
}
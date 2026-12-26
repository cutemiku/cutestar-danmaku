import { useRef, useState } from "react";
import { QRCodeCanvas } from "qrcode.react";
import { listLanAddresses } from "../api";
import type { Activity } from "../types";

function participantOrigin(value: string) {
  try {
    const u = new URL(value);
    if (!["http:", "https:"].includes(u.protocol) || u.username || u.password ||
        u.pathname !== "/" || u.search || u.hash || u.origin.length > 512) return "";
    if (/^(localhost\.?|127\..*|0\.0\.0\.0|\[::1?\])$/i.test(u.hostname)) return "";
    return u.origin;
  } catch {
    return "";
  }
}

export default function ActivityQr({ activity, adminToken }: { activity: Activity; adminToken: string }) {
  const dialog = useRef<HTMLDialogElement>(null);
  const canvas = useRef<HTMLCanvasElement>(null);
  const link = useRef<HTMLInputElement>(null);
  const [base, setBase] = useState(participantOrigin(location.origin));
  const [addresses, setAddresses] = useState<string[]>([]);
  const [mobile, setMobile] = useState(false);
  const [expanded, setExpanded] = useState(false);
  const [notice, setNotice] = useState("");
  const origin = participantOrigin(base);
  const code = encodeURIComponent(activity.public_code);
  const url = origin && origin + (mobile ? "/m/?code=" : "/e/") + code;

  async function open() {
    setNotice("");
    dialog.current?.showModal();
    try {
      const ips = await listLanAddresses(adminToken);
      setAddresses(ips.map(ip => {
        const candidate = new URL(location.origin);
        candidate.hostname = ip;
        return candidate.origin;
      }));
    } catch {
      setAddresses([]);
    }
  }

  async function copy() {
    try {
      await navigator.clipboard.writeText(url);
      setNotice("链接已复制");
    } catch {
      link.current?.select();
      setNotice(document.execCommand("copy") ? "链接已复制" : "链接已选中，请手动复制");
    }
  }

  function download() {
    if (!canvas.current) return;
    const a = document.createElement("a");
    a.download = activity.public_code + ".png";
    a.href = canvas.current.toDataURL("image/png");
    a.click();
  }

  function changeBase(value: string) {
    setBase(value);
    setNotice("");
  }

  return <>
    <button className="outline-button" onClick={open}>活动二维码</button>
    <dialog ref={dialog} className={"activity-qr" + (expanded ? " expanded" : "")}
      aria-labelledby="qr-title" onClose={() => setExpanded(false)}>
      <div className="qr-row">
        <h2 id="qr-title">{activity.name}</h2>
        <button className="text-button" onClick={() => dialog.current?.close()}>关闭</button>
      </div>
      {!expanded && <>
        <label htmlFor="qr-origin">参与者访问地址（含协议和端口）</label>
        <input id="qr-origin" value={base} placeholder="http://192.168.1.100:8080"
          onChange={e => changeBase(e.target.value)} />
        {addresses.length > 0 && <div className="qr-row">
          {addresses.map(value => <button key={value} className="text-button"
            onClick={() => changeBase(value)}>{value}</button>)}
        </div>}
        <p>局域网请选手机能访问的电脑地址。若使用 Docker，请填写宿主机地址。打印前请用手机试扫。</p>
        <label>参与入口　<select className="activity-select" value={mobile ? "mobile" : "web"}
          onChange={e => { setMobile(e.target.value === "mobile"); setNotice(""); }}>
          <option value="web">标准参与页</option>
          <option value="mobile">轻量发送端（需部署 /m/）</option>
        </select></label>
      </>}
      {url ? <>
        <QRCodeCanvas ref={canvas} value={url} size={768} marginSize={4} level="M"
          title="扫码参加活动" />
        <strong>扫码参与 · {activity.public_code}</strong>
        {!expanded && <input aria-label="参与链接" ref={link} readOnly value={url} onFocus={e => e.target.select()} />}
        <div className="qr-row">
          {!expanded && <>
            <button className="outline-button" onClick={copy}>复制链接</button>
            <button className="outline-button" onClick={download}>下载 PNG</button>
          </>}
          <button className="outline-button" onClick={() => setExpanded(!expanded)}>
            {expanded ? "返回设置" : "全屏展示"}
          </button>
        </div>
        {!expanded && <span role="status">{notice}</span>}
      </> : <p role="status">请选择或输入站点地址，不能使用 localhost、回环地址或带路径的链接。</p>}
    </dialog>
  </>;
}

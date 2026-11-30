import { createHash, randomBytes, timingSafeEqual } from "node:crypto";
import type { IncomingMessage } from "node:http";
import { TLSSocket } from "node:tls";

const COOKIE = "foundation_panel";
type Credentials = { authorization?: string; cookie?: string };

function digest(value: string): Buffer {
  return createHash("sha256").update(value, "utf8").digest();
}

/** ブラウザのログインには共有キーと別のセッション値を使う。 */
export class PanelAuth {
  private readonly keyHash?: Buffer;
  private readonly session = randomBytes(32).toString("base64url");
  private readonly sessionHash = digest(this.session);

  constructor(key?: string) {
    this.keyHash = key ? digest(key) : undefined;
  }

  get required(): boolean {
    return this.keyHash !== undefined;
  }

  acceptsKey(value: unknown): boolean {
    return typeof value === "string" && this.keyHash !== undefined &&
      timingSafeEqual(this.keyHash, digest(value));
  }

  allows({ cookie, authorization }: Credentials): boolean {
    if (!this.required) return true;
    if (authorization?.startsWith("Bearer ") && this.acceptsKey(authorization.slice(7))) return true;
    const session = cookie?.split(";").map((part) => part.trim())
      .find((part) => part.startsWith(COOKIE + "="))?.slice(COOKIE.length + 1);
    return session !== undefined && timingSafeEqual(this.sessionHash, digest(session));
  }

  cookie(secure: boolean): string {
    return COOKIE + "=" + this.session + "; HttpOnly; SameSite=Strict; Path=/" + (secure ? "; Secure" : "");
  }
}

export function allowsSpecWithoutKey(bindHost: string, authority?: string): boolean {
  return bindHost === "127.0.0.1" && /^(localhost|127\.0\.0\.1)(:\d+)?$/i.test(authority ?? "");
}

/** ブラウザ以外の Unity は Origin を省略して接続できる。 */
export function allowsWebSocketOrigin(origin?: string, host?: string): boolean {
  if (!origin) return true;
  try {
    const url = new URL(origin);
    return (url.protocol === "http:" || url.protocol === "https:") && url.host === host?.toLowerCase();
  } catch {
    return false;
  }
}

export function usesHttps(req: IncomingMessage): boolean {
  return (req.socket instanceof TLSSocket && req.socket.encrypted) ||
    req.headers["x-forwarded-proto"] === "https";
}

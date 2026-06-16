import { api } from "./apiClient";

export interface MeResponse { email: string }

export const authApi = {
  login:    (email: string, password: string) =>
    api.post("/api/auth/login", { email, password }),
  register: (email: string, password: string) =>
    api.post("/api/auth/register", { email, password }),
  me:       () => api.get<MeResponse>("/api/auth/me"),
  logout:   () => api.post("/api/auth/logout"),
};

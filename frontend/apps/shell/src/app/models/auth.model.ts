import {JwtPayload} from "jwt-decode";

export interface LoginRequest {
  email: string;
  password: string;
}

export interface LoginResponse {
  accessToken: string;
  refreshToken: string;
}

export interface LogoutRequest {
  token: string;
  refreshToken: string;
}

export interface RegisterRequest {
  email: string;
  password: string;
  firstName: string;
  lastName: string;
}

export interface AuthToken {
  accessToken: string;
  refreshToken: string;
}

export interface DecodedToken extends JwtPayload {
  given_name: string;
  family_name: string;
  email: string;
  roles: string[];
}

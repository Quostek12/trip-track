import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import {LoginRequest, LoginResponse, RegisterRequest} from '../models/auth.model';

@Injectable({ providedIn: 'root' })
export class AuthEndpointsService {
  private readonly http = inject(HttpClient);

  login(request: LoginRequest): Observable<LoginResponse> {
    return this.http.post<LoginResponse>('/auth/login', request);
  }

  register(request: RegisterRequest): Observable<LoginResponse> {
    return this.http.post<LoginResponse>('/auth/register', request);
  }
}

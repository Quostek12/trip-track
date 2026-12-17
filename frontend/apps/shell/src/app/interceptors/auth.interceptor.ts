import { HttpInterceptorFn } from '@angular/common/http';
import {Router} from "@angular/router";
import {inject} from "@angular/core";
import {EMPTY} from "rxjs";
import {AuthToken, DecodedToken} from "../models/auth.model";
import {jwtDecode} from "jwt-decode";

export const authInterceptor: HttpInterceptorFn = (req, next) => {
  const router = inject(Router);

  const token = sessionStorage.getItem('triptrack.auth') as unknown as AuthToken
  if (!token) {
    void router.navigate(['/login']);
    return EMPTY
  }

  const decoded: DecodedToken = jwtDecode(token.accessToken)

  return next(req);
};

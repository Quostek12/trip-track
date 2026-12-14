import {Routes} from '@angular/router';
import {loadRemoteModule} from "@angular-architects/native-federation";

export const appRoutes: Routes = [
  {
    path: 'login',
    loadComponent: () => import('./components/login-page').then(m => m.LoginPage),
  },
  {
    path: 'trips',
    loadChildren: () => loadRemoteModule('trips', './Routes').then(m => m.appRoutes)
  },
  {
    path: 'planner',
    loadChildren: () => loadRemoteModule('planner', './Routes').then(m => m.appRoutes)
  },
  {
    path: 'profile',
    loadChildren: () => loadRemoteModule('profile', './Routes').then(m => m.appRoutes)
  },
  {
    path: '',
    redirectTo: 'trips',
    pathMatch: 'full',
  }
];

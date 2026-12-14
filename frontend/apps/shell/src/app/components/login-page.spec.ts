import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { LoginPage } from './login-page';

describe('LoginPage', () => {
  let component: LoginPage;
  let fixture: ComponentFixture<LoginPage>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [LoginPage],
      providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])],
    }).compileComponents();

    fixture = TestBed.createComponent(LoginPage);
    component = fixture.componentInstance;
    await fixture.whenStable();
  });

  afterEach(() => {
    TestBed.inject(HttpTestingController).verify();
    sessionStorage.removeItem('triptrack.auth');
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('submits credentials, handles rejection and saves tokens after retry', async () => {
    const page: HTMLElement = fixture.nativeElement;
    const http = TestBed.inject(HttpTestingController);
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigateByUrl').mockResolvedValue(true);
    const enter = (selector: string, value: string) => {
      const input = page.querySelector<HTMLInputElement>(selector)!;
      input.value = value;
      input.dispatchEvent(new Event('input'));
    };
    const submit = () => page.querySelector('form')!.dispatchEvent(new Event('submit', { cancelable: true }));

    submit();
    http.expectNone('/auth/login');
    enter('#login-email', 'user@example.com');
    enter('#login-password', 'test-password');
    submit();
    const denied = http.expectOne({ method: 'POST', url: '/auth/login' });
    expect(denied.request.body).toEqual({ email: 'user@example.com', password: 'test-password' });
    denied.flush('Niepoprawne dane logowania.', { status: 401, statusText: 'Unauthorized' });
    await fixture.whenStable();
    expect(page.querySelector('[role="alert"]')?.textContent).toContain('Niepoprawne dane logowania.');

    submit();
    const tokens = { accessToken: 'access', refreshToken: 'refresh' };
    http.expectOne({ method: 'POST', url: '/auth/login' }).flush(tokens);
    expect(sessionStorage.getItem('triptrack.auth')).toBe(JSON.stringify(tokens));
    expect(navigate).toHaveBeenCalledWith('/trips');
  });
});

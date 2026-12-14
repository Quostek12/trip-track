import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { AuthEndpointsService } from './auth-endpoints.service';

describe('AuthEndpointsService', () => {
  let service: AuthEndpointsService;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    service = TestBed.inject(AuthEndpointsService);
  });

  it('should be created', () => {
    expect(service).toBeTruthy();
  });
});

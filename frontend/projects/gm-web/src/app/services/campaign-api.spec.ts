import { HttpErrorResponse, provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { API_BASE_URL } from '@shared/config/api-base-url';
import { CampaignApi } from '@shared/services/campaign-api.service';
import { campaignErrorMessage } from '@shared/utils/campaign-error-message';

describe('Shared campaign API client', () => {
  afterEach(() => TestBed.inject(HttpTestingController).verify());

  it('supports an absolute mobile API URL without a duplicate slash', () => {
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        { provide: API_BASE_URL, useValue: 'https://campaign.example/api/' },
      ],
    });

    let result: unknown;
    TestBed.inject(CampaignApi).list().subscribe((campaigns) => result = campaigns);
    TestBed.inject(HttpTestingController).expectOne('https://campaign.example/api/campaigns').flush([]);

    expect(result).toEqual([]);
  });
});

describe('Campaign error messages', () => {
  it('distinguishes validation, permissions, connection, and unexpected failures', () => {
    expect(campaignErrorMessage(new HttpErrorResponse({ status: 400 }))).toContain('Check the campaign name');
    expect(campaignErrorMessage(new HttpErrorResponse({ status: 403 }))).toContain('do not have access');
    expect(campaignErrorMessage(new HttpErrorResponse({ status: 0 }))).toContain('Cannot reach');
    expect(campaignErrorMessage(new Error('Unexpected'))).toContain('request failed');
  });
});

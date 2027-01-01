import { describeChanges } from './auditChanges';

describe('audit changes', () => {
  it('reads as field and value pairs without identifiers or empty values', () => {
    const json = '{"Id":"1","OwnerId":"2","Title":"Town hall","Capacity":50,"Location":null}';

    expect(describeChanges(json)).toBe('Title: Town hall, Capacity: 50');
  });

  it('keeps text that is not a snapshot, and shows nothing for none', () => {
    expect(describeChanges('not json')).toBe('not json');
    expect(describeChanges(null)).toBe('');
  });
});

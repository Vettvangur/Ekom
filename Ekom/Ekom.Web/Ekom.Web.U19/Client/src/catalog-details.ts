import type { UmbControllerHost } from '@umbraco-cms/backoffice/controller-api';
import { UmbImagingRepository, type UmbImagingCropMode } from '@umbraco-cms/backoffice/imaging';

export type Detail = { key: string; sku: string; image: string; published: boolean; available: boolean; thumbnail?: string };

export async function loadCatalogDetails(host: UmbControllerHost, keys: string[], documentKey?: string | null) {
  const response = await fetch('/ekom/backoffice/CatalogPicker/details', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ keys, documentKey }),
  });
  if (!response.ok) return new Map<string, Detail>();
  const rows = await response.json() as Detail[];

  const images = [...new Set(rows.map(row => row.image).filter(Boolean))];
  if (images.length) {
    const imaging = new UmbImagingRepository(host);
    try {
      const { data } = await imaging.requestResizedItems(images, { width: 88, height: 88, mode: 'Max' as UmbImagingCropMode });
      const urls = new Map(data?.map(image => [image.unique, image.url]));
      for (const row of rows) row.thumbnail = urls.get(row.image) ?? undefined;
    } catch {
      // A missing image must not prevent selection.
    } finally {
      imaging.destroy();
    }
  }
  return new Map(rows.map(row => [row.key, row]));
}

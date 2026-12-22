export interface Beer {
  id: number,

  // Core Identifiers
  name: string,
  brewery: string,
  countryCode: string | null,
  style: string,
  abv: number | null,
  ibu: number | null,

  // Experience
  appearance: string | null,
  tastingNotes: string | null,
  generalNotes: string | null,
  photoUrl: string | null,
  thumbnailUrl: string | null,
  originalPhotoUrl: string | null,
}

export type CreateBeerInput = Omit<Beer, "id" | "countryCode" | "photoUrl" | "thumbnailUrl" | "originalPhotoUrl"> & {
  countryCode: string;
  photoId: string | null;
};

export type UpdateBeerInput = CreateBeerInput & {
  id: number;
  removePhoto: boolean;
};

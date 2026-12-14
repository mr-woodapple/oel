import type { Beer } from "@/models/Beer";
import type { ServingFormat } from "@/data/servingFormats";

export interface BeerLogLocation {
  name: string | null;
  latitude: number | null;
  longitude: number | null;
}

export interface BeerLog {
  id: number;
  rating: number;
  format: ServingFormat;
  location: BeerLogLocation | null;
  dateLogged: string;
  beerId: number;
  beer?: Beer | null;
  photoUrl: string | null;
  thumbnailUrl: string | null;
  originalPhotoUrl: string | null;
}

export type CreateBeerLogInput = Omit<BeerLog, "id" | "beer" | "location" | "photoUrl" | "thumbnailUrl" | "originalPhotoUrl"> & {
  location: BeerLogLocation | null;
  photoId: string | null;
};

export type UpdateBeerLogInput = CreateBeerLogInput & {
  id: number;
  photoId: string | null;
  removePhoto: boolean;
};

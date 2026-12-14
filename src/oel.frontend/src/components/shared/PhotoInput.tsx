import { useRef, useState, type ChangeEvent } from "react";
import { Check, ImagePlus, LoaderCircle, X } from "lucide-react";

import type { PhotoUpload } from "@/api/hooks/usePhotoUpload";
import { PhotoFrame } from "@/components/shared/PhotoViewer";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";

const maxPhotoSize = 10 * 1024 * 1024;
const acceptedPhotoTypes = new Set([
  "image/jpeg",
  "image/png",
  "image/webp",
  "image/gif",
  "image/avif",
  "image/heic",
  "image/heif",
]);

type PhotoInputProps = {
  id: string;
  upload: PhotoUpload;
  disabled?: boolean;
  existingPhotoUrl?: string | null;
  existingPhotoRemoved?: boolean;
  onExistingPhotoRemovedChange?: (removed: boolean) => void;
};

export function PhotoInput({
  id,
  upload,
  disabled = false,
  existingPhotoUrl = null,
  existingPhotoRemoved = false,
  onExistingPhotoRemovedChange,
}: PhotoInputProps) {
  const inputRef = useRef<HTMLInputElement>(null);
  const [error, setError] = useState<string | null>(null);

  function handleChange(event: ChangeEvent<HTMLInputElement>) {
    const selectedPhoto = event.target.files?.[0] ?? null;
    setError(null);

    if (selectedPhoto && selectedPhoto.type && !acceptedPhotoTypes.has(selectedPhoto.type)) {
      setError("Bitte wähle ein JPEG-, PNG-, WebP-, GIF-, AVIF-, HEIC- oder HEIF-Bild aus.");
      event.target.value = "";
      return;
    }

    if (selectedPhoto && selectedPhoto.size > maxPhotoSize) {
      setError("Das Foto darf höchstens 10 MB groß sein.");
      event.target.value = "";
      return;
    }

    if (selectedPhoto) {
      onExistingPhotoRemovedChange?.(false);
      void upload.select(selectedPhoto);
    }
    event.target.value = "";
  }

  function removePhoto() {
    setError(null);
    if (upload.selection) {
      upload.clear();
      return;
    }

    if (existingPhotoUrl) onExistingPhotoRemovedChange?.(true);
  }

  const displayedPhotoUrl = upload.selection?.uploaded?.displayUrl ?? upload.selection?.previewUrl ?? (
    existingPhotoUrl && !existingPhotoRemoved ? existingPhotoUrl : null
  );

  return (
    <div className="grid gap-2" aria-busy={upload.selection?.status === "uploading"}>
      <Label htmlFor={id} className="text-sm font-medium text-foreground">Foto</Label>
      {displayedPhotoUrl && (
        <div className="relative overflow-hidden rounded-lg border bg-muted">
          <PhotoPreview key={displayedPhotoUrl} url={displayedPhotoUrl} />
          <Button
            type="button"
            size="icon"
            variant="secondary"
            className="absolute right-3 top-3"
            onClick={removePhoto}
            aria-label="Foto entfernen"
            disabled={disabled}
          >
            <X />
          </Button>
        </div>
      )}
      <div className={displayedPhotoUrl ? "sr-only" : "relative"}>
        <ImagePlus className="pointer-events-none absolute left-3 top-1/2 size-4 -translate-y-1/2 text-muted-foreground" />
        <Input
          ref={inputRef}
          id={id}
          type="file"
          accept="image/jpeg,image/png,image/webp,image/gif,image/avif,image/heic,image/heif"
          className="pl-10 file:mr-3"
          onChange={handleChange}
          disabled={disabled}
          tabIndex={displayedPhotoUrl ? -1 : undefined}
          aria-describedby={`${id}-help${error || upload.selection?.error ? ` ${id}-error` : ""}`}
          aria-invalid={Boolean(error || upload.selection?.error)}
        />
      </div>
      {displayedPhotoUrl && (
        <Button type="button" variant="outline" className="justify-self-start" disabled={disabled}
          onClick={() => inputRef.current?.click()}>
          Anderes Foto auswählen
        </Button>
      )}
      <p id={`${id}-help`} className="text-xs text-muted-foreground">
        Optional · Maximal 10 MB · 50 Megapixel
      </p>
      <div role="status" aria-live="polite" className="text-sm text-muted-foreground">
        {upload.selection?.status === "uploading" && (
          <p className="flex items-center gap-2"><LoaderCircle className="size-4 motion-safe:animate-spin" />Foto wird hochgeladen …</p>
        )}
        {upload.selection?.status === "success" && (
          <p className="flex items-center gap-2"><Check className="size-4" />Foto hochgeladen</p>
        )}
      </div>
      {(error || upload.selection?.error) && (
        <p id={`${id}-error`} role="alert" className="text-sm text-destructive">{error ?? upload.selection?.error}</p>
      )}
      {upload.selection?.status === "error" && (
        <Button type="button" variant="outline" className="justify-self-start" disabled={disabled}
          onClick={() => { if (upload.selection) void upload.select(upload.selection.file); }}>
          Erneut hochladen
        </Button>
      )}
    </div>
  );
}

function PhotoPreview({ url }: { url: string }) {
  const [failed, setFailed] = useState(false);
  return failed ? (
    <div className="flex aspect-4/3 max-h-72 items-center justify-center p-8 text-sm text-muted-foreground">
      Keine Vorschau verfügbar
    </div>
  ) : (
    <PhotoFrame src={url} alt="Vorschau des Fotos" className="max-h-72 rounded-none" onError={() => setFailed(true)} />
  );
}

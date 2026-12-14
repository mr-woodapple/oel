import { useCallback, useEffect, useRef, useState } from "react";
import { useMutation } from "@tanstack/react-query";

import { fetchApi } from "@/api/api";
import { PHOTO_API_ROUTE, photoKeys } from "@/api/queries/photoQueries";

type UploadedPhoto = {
  id: string;
  thumbnailUrl: string;
  displayUrl: string;
  originalUrl: string;
};

type Selection = {
  file: File;
  previewUrl: string;
  uploaded: UploadedPhoto | null;
  status: "uploading" | "error" | "success";
  error: string | null;
};

export function usePhotoUpload(open: boolean, sourceId?: number) {
  const [selection, setSelection] = useState<Selection | null>(null);
  const active = useRef<{ controller: AbortController; previewUrl: string } | null>(null);
  const { mutateAsync, reset } = useMutation({
    mutationKey: photoKeys.upload,
    gcTime: 0,
    mutationFn: ({ file, signal }: { file: File; signal: AbortSignal }) => {
      const body = new FormData();
      body.append("photo", file);
      return fetchApi<UploadedPhoto>(PHOTO_API_ROUTE, { method: "POST", body, signal });
    },
  });

  const cancel = useCallback(() => {
    active.current?.controller.abort();
    if (active.current) URL.revokeObjectURL(active.current.previewUrl);
    active.current = null;
    reset();
  }, [reset]);

  useEffect(() => {
    cancel();
    // Reset the draft when the owning drawer opens, closes, or changes entity.
    // oxlint-disable-next-line react/set-state-in-effect
    setSelection(null);
    return cancel;
  }, [open, sourceId, cancel]);

  function clear() {
    cancel();
    setSelection(null);
  }

  async function select(file: File) {
    cancel();
    const request = { controller: new AbortController(), previewUrl: URL.createObjectURL(file) };
    active.current = request;
    setSelection({ file, previewUrl: request.previewUrl, uploaded: null, status: "uploading", error: null });
    try {
      const uploaded = await mutateAsync({ file, signal: request.controller.signal });
      if (active.current !== request) return;
      setSelection({ file, previewUrl: request.previewUrl, uploaded, status: "success", error: null });
    } catch (error) {
      if (active.current !== request || request.controller.signal.aborted) return;
      const message = error instanceof Error ? error.message : "";
      setSelection({
        file, previewUrl: request.previewUrl, uploaded: null, status: "error",
        error: message.includes("50 megapixels")
          ? "Das Foto darf höchstens 50 Megapixel haben. Bitte wähle ein kleineres Bild."
          : message.includes("decoded") || message.includes("format") || message.includes("supported")
            ? "Das Foto konnte nicht verarbeitet werden. Bitte wähle eine gültige Bilddatei."
            : "Das Foto konnte nicht hochgeladen werden. Versuche es erneut oder entferne es.",
      });
    }
  }

  return {
    selection,
    photoId: selection?.uploaded?.id ?? null,
    blocked: selection !== null && selection.status !== "success",
    select,
    clear,
  };
}

export type PhotoUpload = ReturnType<typeof usePhotoUpload>;

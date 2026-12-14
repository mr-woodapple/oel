import { useState } from "react";
import { Download, ImageOff, LoaderCircle, Maximize2, X } from "lucide-react";
import { cn } from "cn";

import { Button } from "@/components/ui/button";
import { Dialog, DialogClose, DialogContent, DialogTitle } from "@/components/ui/dialog";

type PhotoFrameProps = {
  src: string;
  alt: string;
  backdropSrc?: string | null;
  className?: string;
  onError?: () => void;
};

// Shows any orientation uncropped in a fixed frame; the letterbox is filled with a blurred copy.
export function PhotoFrame({ src, alt, backdropSrc, className, onError }: PhotoFrameProps) {
  return (
    <div className={cn("relative isolate aspect-4/3 max-h-[60svh] w-full overflow-hidden rounded-xl bg-muted", className)}>
      <img
        src={backdropSrc ?? src}
        alt=""
        aria-hidden
        className="absolute inset-0 -z-10 size-full scale-125 object-cover blur-2xl brightness-75 saturate-125"
      />
      <img src={src} alt={alt} className="size-full object-contain" onError={onError} />
    </div>
  );
}

type PhotoViewerProps = {
  displayUrl: string;
  thumbnailUrl?: string | null;
  originalUrl?: string | null;
  alt: string;
  className?: string;
};

export function PhotoViewer({ displayUrl, thumbnailUrl, originalUrl, alt, className }: PhotoViewerProps) {
  const [open, setOpen] = useState(false);
  const [failed, setFailed] = useState(false);

  if (failed) {
    return (
      <div className={cn("flex aspect-4/3 max-h-[60svh] w-full flex-col items-center justify-center gap-2 rounded-xl bg-muted text-sm text-muted-foreground", className)}>
        <ImageOff className="size-6" />
        Foto konnte nicht geladen werden
      </div>
    );
  }

  return (
    <Dialog open={open} onOpenChange={setOpen}>
      <button
        type="button"
        onClick={() => setOpen(true)}
        aria-label="Foto vergrößern"
        className={cn("group relative block w-full cursor-zoom-in rounded-xl outline-none focus-visible:ring-3 focus-visible:ring-ring/50", className)}
      >
        <PhotoFrame src={displayUrl} backdropSrc={thumbnailUrl} alt={alt} onError={() => setFailed(true)} />
        <span className="absolute right-3 bottom-3 flex size-9 items-center justify-center rounded-full bg-black/55 text-white transition-transform duration-200 ease-out group-hover:scale-110 group-active:scale-95">
          <Maximize2 className="size-4" />
        </span>
      </button>
      {open && (
        <DialogContent
          showCloseButton={false}
          className="top-0 left-0 flex h-dvh w-screen max-w-none translate-x-0 translate-y-0 flex-col gap-0 rounded-none bg-black p-0 text-white ring-0 sm:max-w-none"
        >
          <DialogTitle className="sr-only">{alt}</DialogTitle>
          <LightboxImage displayUrl={displayUrl} originalUrl={originalUrl} alt={alt} onDismiss={() => setOpen(false)} />
          <div className="absolute inset-x-0 top-0 flex justify-end p-[max(0.75rem,env(safe-area-inset-top))_0.75rem_0.75rem]">
            <DialogClose
              render={<Button size="icon" variant="ghost" className="size-11 rounded-full bg-black/55 text-white hover:bg-black/75 hover:text-white" />}
            >
              <X className="size-5" />
              <span className="sr-only">Schließen</span>
            </DialogClose>
          </div>
          {originalUrl && (
            <div className="flex justify-center p-3 pb-[max(0.75rem,env(safe-area-inset-bottom))]">
              <Button
                render={<a href={originalUrl} />}
                variant="ghost"
                className="h-11 rounded-full px-4 text-sm text-white/85 hover:bg-white/10 hover:text-white"
              >
                <Download /> Original herunterladen
              </Button>
            </div>
          )}
        </DialogContent>
      )}
    </Dialog>
  );
}

type LightboxImageProps = {
  displayUrl: string;
  originalUrl?: string | null;
  alt: string;
  onDismiss: () => void;
};

// Shows the display version immediately and crossfades to the original when the browser can decode it.
function LightboxImage({ displayUrl, originalUrl, alt, onDismiss }: LightboxImageProps) {
  const [original, setOriginal] = useState<"loading" | "ready" | "unavailable">(
    originalUrl && originalUrl !== displayUrl ? "loading" : "unavailable",
  );

  return (
    <div className="relative min-h-0 flex-1" onClick={onDismiss}>
      <img
        src={displayUrl}
        alt={alt}
        className={cn("absolute inset-0 size-full object-contain transition-opacity duration-300 ease-out", original === "ready" && "opacity-0")}
        onClick={(event) => event.stopPropagation()}
      />
      {original !== "unavailable" && originalUrl && (
        <img
          src={originalUrl}
          alt=""
          aria-hidden
          className={cn("absolute inset-0 size-full object-contain transition-opacity duration-300 ease-out", original === "ready" ? "opacity-100" : "opacity-0")}
          onLoad={() => setOriginal("ready")}
          onError={() => setOriginal("unavailable")}
          onClick={(event) => event.stopPropagation()}
        />
      )}
      {original === "loading" && (
        <LoaderCircle aria-label="Originalfoto wird geladen" className="absolute bottom-4 left-4 size-5 text-white/70 motion-safe:animate-spin" />
      )}
    </div>
  );
}

import { useCallback, useEffect, useRef, useState, type FormEvent } from 'react';
import { BrowserMultiFormatReader, type IScannerControls } from '@zxing/browser';
import { Camera, CameraOff, Keyboard, Pause, Play } from 'lucide-react';

type Props = {
  onScan: (barcode: string) => void | Promise<void>;
  isOnline: boolean;
  autoStart?: boolean;
  resumeSignal?: number;
};

export function MobileBarcodeScanner({ onScan, isOnline, autoStart = true, resumeSignal = 0 }: Props) {
  const videoRef = useRef<HTMLVideoElement | null>(null);
  const controlsRef = useRef<IScannerControls | null>(null);
  const onScanRef = useRef(onScan);
  const lastScanRef = useRef({ value: '', at: 0 });
  const mountedRef = useRef(true);
  const resumeRef = useRef(resumeSignal);
  const [manualBarcode, setManualBarcode] = useState('');
  const [isRunning, setIsRunning] = useState(false);
  const [status, setStatus] = useState('Kamera hazırlanıyor...');

  useEffect(() => { onScanRef.current = onScan; }, [onScan]);

  const stopCamera = useCallback(() => {
    controlsRef.current?.stop();
    controlsRef.current = null;
    if (videoRef.current?.srcObject instanceof MediaStream) {
      videoRef.current.srcObject.getTracks().forEach((track) => track.stop());
      videoRef.current.srcObject = null;
    }
    setIsRunning(false);
  }, []);

  const startCamera = useCallback(async () => {
    stopCamera();
    if (!isOnline) {
      setStatus('Bağlantı yok. Kamera ile sorgulama yapılamaz.');
      return;
    }
    if (!navigator.mediaDevices?.getUserMedia) {
      setStatus('Bu cihazda kamera bulunamadı. Manuel barkod girişi kullanılabilir.');
      return;
    }

    setStatus('Kamera izni bekleniyor...');
    try {
      const reader = new BrowserMultiFormatReader();
      controlsRef.current = await reader.decodeFromConstraints(
        { video: { facingMode: { ideal: 'environment' } } },
        videoRef.current ?? undefined,
        (result, _error, controls) => {
          const value = result?.getText().trim();
          if (!value) return;
          const now = Date.now();
          if (lastScanRef.current.value === value && now - lastScanRef.current.at < 1800) return;
          lastScanRef.current = { value, at: now };
          controls.stop();
          controlsRef.current = null;
          setIsRunning(false);
          setStatus(`Okundu: ${value}`);
          navigator.vibrate?.(90);
          void onScanRef.current(value);
        },
      );
      if (mountedRef.current) {
        setIsRunning(true);
        setStatus('Kamera açık');
      }
    } catch (error) {
      setIsRunning(false);
      const denied = error instanceof DOMException && error.name === 'NotAllowedError';
      setStatus(denied
        ? 'Kamera izni verilmedi. Tarayıcı ayarlarından izin verin veya barkodu manuel girin.'
        : 'Kamera açılamadı. Barkodu manuel girebilirsiniz.');
    }
  }, [isOnline, stopCamera]);

  useEffect(() => {
    mountedRef.current = true;
    if (autoStart) void startCamera();
    return () => {
      mountedRef.current = false;
      stopCamera();
    };
  }, [autoStart, startCamera, stopCamera]);

  useEffect(() => {
    if (resumeSignal !== resumeRef.current) {
      resumeRef.current = resumeSignal;
      void startCamera();
    }
  }, [resumeSignal, startCamera]);

  function submitManual(event: FormEvent) {
    event.preventDefault();
    const value = manualBarcode.trim();
    if (!value || !isOnline) return;
    stopCamera();
    setManualBarcode('');
    setStatus(`Girildi: ${value}`);
    navigator.vibrate?.(60);
    void onScanRef.current(value);
  }

  return (
    <section className="mobile-scanner">
      <div className="mobile-camera-frame">
        <video ref={videoRef} muted playsInline />
        {!isRunning && <CameraOff className="camera-placeholder" aria-hidden="true" />}
      </div>
      <div className="scanner-toolbar">
        <span><Camera size={18} /> {status}</span>
        <button className="mobile-icon-button light" type="button" title={isRunning ? 'Kamerayı duraklat' : 'Kamerayı aç'} onClick={isRunning ? stopCamera : startCamera} disabled={!isOnline}>
          {isRunning ? <Pause /> : <Play />}
        </button>
      </div>
      <form className="mobile-manual-barcode" onSubmit={submitManual}>
        <input value={manualBarcode} onChange={(event) => setManualBarcode(event.target.value)} inputMode="numeric" placeholder="Barkodu manuel girin" aria-label="Manuel barkod" />
        <button className="mobile-secondary-button" type="submit" disabled={!isOnline || !manualBarcode.trim()}><Keyboard /> Kullan</button>
      </form>
    </section>
  );
}

const recordings = new Map();
const transcribeRoute = "/transcribe";
const defaultRequestTimeoutMs = 180000;

export async function enumerateInputDevices() {
    if (!navigator.mediaDevices?.enumerateDevices) {
        throw new Error("Webbläsaren stöder inte mikrofonåtkomst.");
    }

    const devices = await navigator.mediaDevices.enumerateDevices();
    return devices
        .filter(device => device.kind === "audioinput")
        .map((device, index) => ({
            deviceId: device.deviceId,
            label: device.label || `Mikrofon ${index + 1}`
        }));
}

export async function startRecording(recordingId, deviceId) {
    if (recordings.has(recordingId)) {
        throw new Error("En diktering pågår redan.");
    }
    if (!navigator.mediaDevices?.getUserMedia || !globalThis.MediaRecorder) {
        throw new Error("Webbläsaren saknar stöd för mikrofoninspelning.");
    }

    let stream;
    try {
        stream = await navigator.mediaDevices.getUserMedia({
            audio: deviceId
                ? { deviceId: { exact: deviceId } }
                : true
        });
        const mimeType = [
            "audio/webm;codecs=opus",
            "audio/ogg;codecs=opus",
            "audio/webm",
            "audio/ogg"
        ].find(type => MediaRecorder.isTypeSupported(type));
        const recorder = mimeType
            ? new MediaRecorder(stream, { mimeType })
            : new MediaRecorder(stream);
        const chunks = [];
        recorder.addEventListener("dataavailable", event => {
            if (event.data.size > 0) {
                chunks.push(event.data);
            }
        });
        recordings.set(recordingId, { recorder, stream, chunks });
        recorder.start();
    } catch (error) {
        stream?.getTracks().forEach(track => track.stop());
        throw new Error(friendlyMicrophoneError(error));
    }
}

export async function stopAndTranscribe(recordingId, serviceUrl) {
    const recording = recordings.get(recordingId);
    if (!recording) {
        throw new Error("Ingen inspelning pågår.");
    }

    recordings.delete(recordingId);
    const { recorder, stream, chunks } = recording;
    const blob = await new Promise((resolve, reject) => {
        recorder.addEventListener("stop", () => {
            const recordingBlob = new Blob(chunks, {
                type: recorder.mimeType || "audio/webm"
            });
            if (recordingBlob.size === 0) {
                reject(new Error("Inspelningen innehöll inget ljud."));
                return;
            }
            resolve(recordingBlob);
        }, { once: true });
        recorder.addEventListener("error", event => {
            reject(event.error || new Error("Inspelningen misslyckades."));
        }, { once: true });
        recorder.stop();
    }).finally(() => stream.getTracks().forEach(track => track.stop()));

    const controller = new AbortController();
    const timeout = setTimeout(
        () => controller.abort(),
        defaultRequestTimeoutMs);
    try {
        const form = new FormData();
        form.append("audio", blob, getRecordingFilename(blob));
        const url = new URL(transcribeRoute, serviceUrl);
        const response = await fetch(url, {
            method: "POST",
            body: form,
            signal: controller.signal
        });
        const body = await response.json().catch(() => null);
        if (!response.ok) {
            throw new Error(body?.detail || body?.title ||
                `STT-tjänsten svarade med HTTP ${response.status}.`);
        }
        if (typeof body?.text !== "string" || !body.text.trim()) {
            throw new Error("STT-tjänsten returnerade ingen text.");
        }
        return body.text;
    } catch (error) {
        if (error?.name === "AbortError") {
            throw new Error("STT-tjänsten tog för lång tid. Försök igen.");
        }
        if (error instanceof TypeError) {
            throw new Error("STT-tjänsten kunde inte nås. Kontrollera att den körs.");
        }
        throw error;
    } finally {
        clearTimeout(timeout);
    }
}

export function insertText(targetId, currentValue, text) {
    const element = document.getElementById(targetId);
    const value = element && typeof element.value === "string"
        ? element.value
        : currentValue;

    if (!element || typeof element.setRangeText !== "function") {
        const separator = value && !/\s$/.test(value) ? " " : "";
        return `${value}${separator}${text}`;
    }

    const canUseSelection =
        document.activeElement === element &&
        Number.isInteger(element.selectionStart) &&
        Number.isInteger(element.selectionEnd);
    const start = canUseSelection ? element.selectionStart : value.length;
    const end = canUseSelection ? element.selectionEnd : value.length;
    const before = value.slice(0, start);
    const after = value.slice(end);
    const prefix = before && !/\s$/.test(before) ? " " : "";
    const suffix = after && !/^\s/.test(after) ? " " : "";
    const insertion = `${prefix}${text}${suffix}`;
    element.setRangeText(insertion, start, end, "end");
    element.dispatchEvent(new Event("input", { bubbles: true }));
    return element.value;
}

export function cancelRecording(recordingId) {
    const recording = recordings.get(recordingId);
    if (!recording) {
        return;
    }

    recordings.delete(recordingId);
    if (recording.recorder.state !== "inactive") {
        recording.recorder.stop();
    }
    recording.stream.getTracks().forEach(track => track.stop());
}

function getRecordingFilename(blob) {
    const type = blob.type.toLowerCase();
    const extension = type.includes("ogg")
        ? "ogg"
        : type.includes("webm")
            ? "webm"
            : type.includes("wav")
                ? "wav"
                : "audio";
    return `recording.${extension}`;
}

function friendlyMicrophoneError(error) {
    if (error?.name === "NotAllowedError" || error?.name === "SecurityError") {
        return "Mikrofonåtkomst nekades. Tillåt mikrofonen i webbläsaren.";
    }
    if (error?.name === "NotFoundError" || error?.name === "OverconstrainedError") {
        return "Ingen mikrofon hittades. Anslut eller välj en mikrofon.";
    }
    if (error?.name === "NotReadableError") {
        return "Mikrofonen kunde inte öppnas. Kontrollera att den inte används av ett annat program.";
    }
    return error?.message || "Mikrofonen kunde inte startas.";
}

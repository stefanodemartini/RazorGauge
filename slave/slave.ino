#include <FastAccelStepper.h>
#include <WiFi.h>
#include <WebServer.h>
#include <WiFiManager.h>

// ===============================
// FW SLAVE - Controllo Motore Passo-Passo
// ===============================
#define FIRMWARE_VERSION "0.6.12"
// 0.6.12 (21/12/2026): GOTOPOS CON FRENATA UNIFORME. Stefano (prova del 21/12 con 0.6.11): rallenta avvicinandosi ma
// si arresta di colpo sul target. Prima: fase 1 veloce fino a 4 cm dal target, poi avanzamento a 400 Hz costanti e
// forceStop a 400 Hz. Ora un solo movimento continuo (runForward) con la velocita' ricalcolata dalla distanza che
// manca, misurata dall'encoder: v = sqrt(2 * GOTOPOS_DECEL * passi_mancanti) (decelerazione costante, velocita' zero
// sul target), limitata fra GOTOPOS_MIN_HZ e GOTOPOS_MAX_HZ. Passi mancanti = impulsi mancanti x passi/impulso misurati
// nel goto stesso (la stima fissa 25 era per difetto con la ruota CNC), meno i passi fatti dall'ultimo CAMBIO
// dell'encoder (non dall'ultima POS: l'encoder conta a impulsi interi, ~27 passi, e la frazione gia' percorsa faceva
// credere che mancasse un impulso in piu' -> arresto a ~156 Hz nella simulazione; col cambio dell'encoder 40-70 Hz).
// Arresto quando l'encoder raggiunge il target (soglia 0), a GOTOPOS_MIN_HZ: nessuno strappo. Sicurezze: stop se
// mancano le POS dal master per 500 ms o se l'encoder non avanza per 3 s (linea che slitta, encoder guasto).
#define FIRMWARE_DATE "2026-12-21"
// 0.6.11 (21/12/2026): GOTOPOS piu' preciso. Arresto quando all'encoder manca <= 1 impulso (era 3 = ~1 mm: nelle prove
// del 25-27/11 il goto si fermava a 1499.90-1499.97 su 1500). Col master 1.0.21 la posizione arriva ogni 50 ms: in creep
// (~16 impulsi/s) il ritardo e' < 1 impulso, quindi l'errore finale atteso e' entro +/-1 impulso (~0.03 cm).
// GOTOPOS SOLO IN AVANTI (Stefano 21/12): il motore tira la linea solo nel verso dello scan; girando al contrario la linea
// si allenta e non torna indietro (servirebbe un motore di trazione dall'altra parte). Un GOTOPOS con verso 'B' o con
// bersaglio non davanti all'encoder viene rifiutato (resta fermo, risponde STATUS:STOP); il moto e' sempre SCAN_DIR_FWD.
// 0.6.10 (18/12/2026): la riga UARTDIAG (mandata al master dopo ogni STATUS?) finisce con ":FW=<versione>", cosi' il
// master 1.0.19 mostra in /gauge la versione dello slave (slaveFw) senza dover conoscere l'IP della diagnostica Wi-Fi.
// 0.6.9 (18/12/2026): dopo un avvolgimento veloce al contrario (FAST_O), fermato, la SCAN ripartiva nel verso opposto.
// startMotion() salva in 'fwd' il verso del movimento; FAST_O chiamava startMotion(!fwd) e quindi invertiva 'fwd', che
// SCAN e FAST_S usavano come verso dello scan. Lo stesso dopo un GOTOPOS all'indietro (fwd = 'B'). Ora il verso dello
// scan e' la costante SCAN_DIR_FWD: SCAN e FAST_S vanno sempre in quel verso, FAST_O sempre nell'altro. 'fwd' resta il
// verso del movimento in corso (GOTOPOS, STATUS).
#define FIRMWARE_FEATURES "UART Control + WiFi diagnostics endpoint + UART RX GPIO pull-up test + UART RX counters over protocol + GOTOPOS two-phase (fast approach + 400Hz creep) + encoder forceStop + non-blocking caliper buffer + porting su ESP32 classico (DevKit V1 30p, RazorBoard) + GOTOPOS ripianificato sull'encoder (fase 1 se lontano, fase 2 finché l'encoder non conferma l'arrivo)"

// -----------------------------
// Pin definitions
// Porting 0.6.0: slave su ESP32 classico (DevKit V1 30 pin, come il master) — pin della scheda RazorBoard.
// Sull'ESP32 classico i GPIO 6-11 sono collegati alla flash: i vecchi pin dello S3 (6, 10, 11) non sono utilizzabili.
#define PUL_PIN 25     // era 4 (S3)
#define DIR_PIN 26     // era 5
#define ENA_PIN 27     // era 6
#define BTN_SCAN 32    // era 10
#define BTN_FAST_S 33  // era 11
#define BTN_FAST_O 34  // era 12 — GPIO34 e solo ingresso, senza pull-up interna: la pull-up 10k e sulla scheda
#define UART_RX 16     // era 21 — RX2, collegato al TX2 (GPIO17) del master
#define UART_TX 17     // era 18 — TX2, collegato al RX2 (GPIO16) del master

// -----------------------------
// UART
HardwareSerial SerialMaster(2);
WebServer diagServer(80);
WiFiManager wifiManager;

// -----------------------------
// Motor parameters
const uint32_t SCAN_HZ = 1500;       // Initial estimate for 2.0 cm/s; closed-loop from master fine-tunes this
const uint32_t FAST_HZ = 12000;
const uint32_t GOTOPOS_MAX_HZ = (uint32_t)(FAST_HZ * 0.55f);  // 6600 Hz — 45% slower than FAST (era 0.70 = 8400, ridotta su richiesta di Stefano 25/11)
const uint32_t ACCEL = 1500;
const uint32_t GOTOPOS_ACCEL       = 800;    // accelerazione alla partenza e per seguire il profilo (passi/s^2)
// 0.6.12: decelerazione del profilo di frenata (passi/s^2). Da 6600 Hz: ~36 000 passi (~45 cm) e ~11 s di frenata.
// Piu' bassa = frenata piu' lunga e dolce. Deve restare < GOTOPOS_ACCEL, che serve al motore per seguire il profilo.
const uint32_t GOTOPOS_DECEL       = 600;
const uint32_t GOTOPOS_MIN_HZ      = 40;     // 0.6.12: velocita' minima negli ultimi passi e all'arresto (~0.05 cm/s)
const unsigned long GOTOPOS_POS_TIMEOUT_MS = 500;   // 0.6.12: nessuna POS dal master -> stop
const unsigned long GOTOPOS_STALL_MS       = 3000;  // 0.6.12: encoder fermo a motore in moto -> stop
const uint32_t FAST_STOP_DECEL = 24000;
const uint32_t MIN_SPEED_HZ = 300;
const uint32_t STEPS_PER_ENC = 25;           // stepper steps per encoder pulse
const int32_t  GOTOPOS_STOP_ENC_STEPS = 0;   // 0.6.12: arresto quando l'encoder raggiunge il target (0.6.11: 1, 0.6.10: 3)

// ── Encoder calibration (deve corrispondere al master) ────────────────────
// Set ENCODER_PPR and WHEEL_CIRC_MM to match your hardware.
// See master.ino for full explanation.
// Formula: PULSES_PER_CM = (PPR × 10) / WHEEL_CIRC_MM
#define ENCODER_PPR_S    600   // encoder datasheet value (same unit as master)
#define WHEEL_CIRC_MM_S  200   // wheel circumference mm (same as master)
const float PULSES_PER_CM = (ENCODER_PPR_S * 10.0f) / WHEEL_CIRC_MM_S;  // 30.0 pulses/cm

// -----------------------------
// State variables
enum Mode { STOPPED, SCAN, FAST_S, FAST_O, GOTOPOS };
Mode mode = STOPPED;
bool fwd = true;                  // verso del movimento in corso (GOTOPOS, STATUS)
const bool SCAN_DIR_FWD = true;   // 0.6.9: verso dello scan, fisso (SCAN e FAST_S); FAST_O = verso opposto
int32_t targetPos = 0;
bool posActive = false;
uint32_t currentDynamicSpeed = 0;

// Encoder-fed position: updated by POS:<steps> messages from master.
int32_t encoderFedPos = 0;
bool encoderPosReceived = false;
bool rxDiagnosticMode = false;
// 0.6.12: stato del goto a frenata uniforme
int32_t  gotoStartStep = 0;          // passi del motore alla partenza
int32_t  gotoStartEnc = 0;           // encoder alla partenza
int32_t  gotoStepAtPos = 0;          // passi del motore all'ultima POS
int32_t  gotoStepAtEdge = 0;         // passi stimati all'ultimo cambio dell'encoder (meta' fra le due POS)
unsigned long gotoLastPosMs = 0;     // ultima POS ricevuta
unsigned long gotoLastEncMoveMs = 0; // ultimo cambio dell'encoder
uint32_t gotoCmdHz = 0;              // ultima velocita' comandata
unsigned long gotoLastUpdMs = 0;

// -----------------------------
// FastAccelStepper objects
FastAccelStepperEngine engine;
FastAccelStepper* stepper = nullptr;

// -----------------------------
// UART buffers
char rxBuffer[64];
size_t rxLen = 0;
String txPending;
bool txPendingFlag = false;
uint32_t uartRxBytes = 0;
uint32_t uartRxLines = 0;
uint32_t uartRxCommands = 0;
String uartLastControlCommand = "NONE";
unsigned long uartLastCommandAt = 0;

// -----------------------------
// Button debounce
unsigned long lastDebounceScan = 0;
unsigned long lastDebounceFastS = 0;
unsigned long lastDebounceFastO = 0;
const unsigned long DEBOUNCE_MS = 250;

// -----------------------------
// Position monitoring
unsigned long lastPosCheck = 0;
int32_t lastPos = 0;
unsigned long lastMoveTime = 0;

// -----------------------------
// Forward declarations
const char* modeToString(Mode m);
void sendStatus();
void transmitPending();
void startMotion(bool forward, uint32_t speedHz, Mode newMode);
void stopMotion();
int32_t getDistanceToGo();
uint32_t calculateDynamicSpeed(int32_t distanceToGo);
void updateDynamicSpeed();
void processCommand(const char* command);
void receiveData();
void appendUartDiagnostics();
void setupDiagnosticsServer();
void checkPositionReached();
void handleButtons();

// -----------------------------
// Helper functions
bool isButtonPressed(int pin) {
  return !digitalRead(pin);
}

const char* modeToString(Mode m) {
  switch (m) {
    case GOTOPOS: return "GOTOPOS";
    case SCAN: return "SCAN";
    case FAST_S: return "FAST_S";
    case FAST_O: return "FAST_O";
    default: return "STOP";
  }
}

// -----------------------------
// Motor control functions
void startMotion(bool forward, uint32_t speedHz, Mode newMode) {
  fwd = forward;
  stepper->setSpeedInHz(speedHz);
  stepper->setAcceleration(ACCEL);
  
  if (forward) {
    stepper->runForward();
  } else {
    stepper->runBackward();
  }
  
  mode = newMode;
  currentDynamicSpeed = speedHz;
  lastMoveTime = millis();
  
  if (newMode == GOTOPOS) {
    posActive = true;
  }
  
  Serial.print("Avvio movimento: ");
  Serial.print(modeToString(newMode));
  Serial.print(" - ");
  Serial.println(forward ? "AVANTI" : "INDIETRO");
}

void stopMotion() {
  if (stepper) {
    if (mode == FAST_S || mode == FAST_O) {
      stepper->setAcceleration(FAST_STOP_DECEL);
      stepper->stopMove();
    } else if (mode == GOTOPOS) {
      // forceStop() cuts power immediately — no deceleration ramp.
      // CRITICAL: stopMove() followed by setAcceleration(ACCEL) would override any
      // FAST_STOP_DECEL set during the slow-zone transition, reverting to 1500 Hz/s
      // and causing 64 cm of coast. forceStop() avoids this entirely.
      // Step loss is acceptable: encoder (not step counter) is the position reference.
      stepper->forceStop();
    } else {
      stepper->stopMove();
    }
    stepper->setAcceleration(ACCEL);  // safe: motor is stopped (forceStop) or decelerating (stopMove)
  }
  mode = STOPPED;
  posActive = false;
  currentDynamicSpeed = 0;
  encoderPosReceived = false;
  Serial.println("Motore STOP");
}

int32_t getDistanceToGo() {
  if (!encoderPosReceived) return INT32_MAX;
  return abs(targetPos - encoderFedPos);
}

// No manual speed ramp needed — FastAccelStepper's move() handles it automatically.

// 0.6.12: passi del motore per impulso dell'encoder, misurati nel goto in corso (25 finche' non e' avanzato abbastanza).
float gotoStepsPerEnc() {
  int32_t pulses = abs(encoderFedPos - gotoStartEnc);
  int32_t steps  = abs(gotoStepAtEdge - gotoStartStep);
  if (pulses < 60) return (float)STEPS_PER_ENC;
  float r = (float)steps / (float)pulses;
  return constrain(r, 15.0f, 40.0f);
}

// 0.6.12: velocita' (Hz) per fermarsi sul target con decelerazione costante GOTOPOS_DECEL.
uint32_t gotoProfileHz() {
  if (!encoderPosReceived) return GOTOPOS_MIN_HZ;
  int32_t remPulses = fwd ? (targetPos - encoderFedPos) : (encoderFedPos - targetPos);
  if (remPulses <= 0) return GOTOPOS_MIN_HZ;
  float spe = gotoStepsPerEnc();
  float sinceEdge = (float)abs(stepper->getCurrentPosition() - gotoStepAtEdge);
  if (sinceEdge > spe) sinceEdge = spe;   // senza nuovo impulso non si puo' essere avanzati di piu' di un impulso
  float remSteps = remPulses * spe - sinceEdge;
  if (remSteps < 0) remSteps = 0;
  float v = sqrtf(2.0f * GOTOPOS_DECEL * remSteps);
  if (v < GOTOPOS_MIN_HZ) v = GOTOPOS_MIN_HZ;
  if (v > GOTOPOS_MAX_HZ) v = GOTOPOS_MAX_HZ;
  return (uint32_t)v;
}

// 0.6.12: ogni 10 ms aggiorna la velocita' secondo il profilo; stop se mancano le POS o l'encoder non avanza.
void gotoUpdate() {
  unsigned long now = millis();
  if (now - gotoLastPosMs > GOTOPOS_POS_TIMEOUT_MS) {
    Serial.println("GOTOPOS interrotto: nessuna posizione dal master");
    stopMotion(); sendStatus(); return;
  }
  if (now - gotoLastEncMoveMs > GOTOPOS_STALL_MS) {
    Serial.println("GOTOPOS interrotto: encoder fermo (linea che slitta?)");
    stopMotion(); sendStatus(); return;
  }
  if (now - gotoLastUpdMs < 10) return;
  gotoLastUpdMs = now;
  uint32_t v = gotoProfileHz();
  // aggiorna solo se cambia di almeno 1% (o 5 Hz): meno lavoro per il generatore di passi
  uint32_t diff = v > gotoCmdHz ? v - gotoCmdHz : gotoCmdHz - v;
  if (diff * 100 >= gotoCmdHz || diff >= 5) {
    gotoCmdHz = v;
    currentDynamicSpeed = v;
    stepper->setSpeedInHz(v);
    stepper->applySpeedAcceleration();
  }
}

void checkPositionReached() {
  if (mode != GOTOPOS || !posActive || !encoderPosReceived) return;

  int32_t signedDist = targetPos - encoderFedPos;
  bool overshot = fwd ? (signedDist < 0) : (signedDist > 0);
  int32_t distanceToGo = abs(signedDist);

  if (overshot || distanceToGo <= GOTOPOS_STOP_ENC_STEPS) {
    if (overshot) Serial.println("⚠ Overshoot rilevato — stop forzato");
    // forceStop(): 0.6.12 a questo punto il profilo ha gia' portato il motore a GOTOPOS_MIN_HZ (40 Hz), niente strappo.
    stepper->forceStop();
    stepper->setAcceleration(ACCEL);
    mode = STOPPED;
    posActive = false;
    currentDynamicSpeed = 0;
    encoderPosReceived = false;
    sendStatus();
    Serial.println("✓ Target raggiunto!");
  }
}

// -----------------------------
// UART communication
void sendStatus() {
  txPending = "STATUS:" + String(modeToString(mode)) + ":" + String(fwd ? "FWD" : "BWD");
  if (mode == GOTOPOS && posActive && encoderPosReceived) {
    int32_t distanceToGo = getDistanceToGo();
    txPending += ":" + String(distanceToGo);
  }
  txPending += "\n";
  txPendingFlag = true;
}

void appendUartDiagnostics() {
  txPending += "UARTDIAG:" + String(uartRxBytes) + ":" +
               String(uartRxLines) + ":" + String(uartRxCommands) + ":" +
               uartLastControlCommand + ":" + WiFi.localIP().toString() +
               ":FW=" + String(FIRMWARE_VERSION) + "\n";   // 0.6.10
  txPendingFlag = true;
}

void transmitPending() {
  if (!txPendingFlag) return;
  if (SerialMaster.availableForWrite() >= (int)txPending.length()) {
    SerialMaster.print(txPending);
    txPendingFlag = false;
    Serial.print("Inviato: ");
    Serial.print(txPending);
  }
}

void processCommand(const char* command) {
  uartRxCommands++;
  uartLastCommandAt = millis();
  if (strcmp(command, "STATUS?") != 0 &&
      strncmp(command, "POS:", 4) != 0 &&
      strncmp(command, "SETHZ:", 6) != 0) {
    uartLastControlCommand = command;
  }
  Serial.print("Ricevuto comando: ");
  Serial.println(command);
  
  // Comandi esistenti
  if (strcmp(command, "SCAN") == 0) {
    startMotion(SCAN_DIR_FWD, SCAN_HZ, SCAN);
    sendStatus();
    return;
  }
  
  if (strcmp(command, "STOP") == 0) {
    stopMotion();
    sendStatus();
    return;
  }
  
  if (strcmp(command, "FAST_S") == 0) {
    startMotion(SCAN_DIR_FWD, FAST_HZ, FAST_S);
    sendStatus();
    return;
  }
  
  if (strcmp(command, "FAST_O") == 0) {
    startMotion(!SCAN_DIR_FWD, FAST_HZ, FAST_O);
    sendStatus();
    return;
  }
  
  if (strcmp(command, "STATUS?") == 0) {
    sendStatus();
    appendUartDiagnostics();
    return;
  }

  // POS:<steps> — encoder position fed by master every ~100ms during GOTOPOS.
  // This is the sole authoritative position source; step counter is not used.
  if (strncmp(command, "POS:", 4) == 0) {
    int32_t newPos = (int32_t)atol(command + 4);
    if (mode == GOTOPOS && posActive) {
      int32_t nowStep = stepper->getCurrentPosition();
      if (newPos != encoderFedPos) {
        gotoLastEncMoveMs = millis();
        gotoStepAtEdge = gotoStepAtPos + (nowStep - gotoStepAtPos) / 2;   // il cambio e' avvenuto fra le due POS
      }
      gotoStepAtPos = nowStep;
      gotoLastPosMs = millis();
    }
    encoderFedPos = newPos;
    encoderPosReceived = true;
    if (mode == GOTOPOS && posActive) {
      checkPositionReached();
    }
    return;
  }

  // Comando GOTOPOS:<target_cm>:<velocita_max>:<encoder_pos>:<F|B>
  // Esempio: GOTOPOS:150:12000:4560:F
  // encoder_pos = current encoder value sent by master so slave knows distance from step 0
  if (strncmp(command, "GOTOPOS:", 8) == 0) {
    char* ptr = (char*)command + 8;
    
    float targetCm = atof(ptr);
    // Convert cm to encoder steps (same constant as master)
    targetPos = (int32_t)(targetCm * PULSES_PER_CM);
    
    // Parse initial encoder position (3rd field after targetCm and maxHz)
    // Format: targetCm:maxHz:encoderPos:dir
    char* p1 = strchr(ptr, ':');                       // → ":maxHz:encoderPos:dir"
    char* p2 = p1 ? strchr(p1 + 1, ':') : nullptr;    // → ":encoderPos:dir"
    if (p2) {
      encoderFedPos = (int32_t)atol(p2 + 1);  // atol stops at ':', safe
      encoderPosReceived = true;
    } else {
      encoderPosReceived = false;  // fallback: wait for first POS update
    }
    
    // Direction from last field (strrchr finds last ':' → ":F" or ":B")
    char* dirPtr = strrchr(ptr, ':');
    bool askedFwd = !(dirPtr && (dirPtr[1] == 'B' || dirPtr[1] == 'b'));
    // 0.6.11: solo in avanti — la linea non torna indietro col motore (vedi intestazione)
    if (!askedFwd || (encoderPosReceived && targetPos <= encoderFedPos)) {
      Serial.println("GOTOPOS rifiutato: bersaglio non davanti alla linea (il motore tira solo in avanti)");
      encoderPosReceived = false;
      sendStatus();   // STATUS:STOP -> il master chiude il goto
      return;
    }
    fwd = SCAN_DIR_FWD;
    
    int32_t initialDist = getDistanceToGo();

    Serial.print("GOTOPOS: target=");
    Serial.print(targetCm);
    Serial.print(" cm (");
    Serial.print(targetPos);
    Serial.print(" enc), encoder iniziale=");
    Serial.print(encoderFedPos);
    Serial.print(", dist=");
    Serial.print(initialDist);
    Serial.print(", direzione=");
    Serial.println(fwd ? "AVANTI" : "INDIETRO");

    mode = GOTOPOS;
    posActive = true;
    // 0.6.12: un solo movimento continuo; la velocita' la decide gotoUpdate() dalla distanza che manca
    gotoStartStep = gotoStepAtPos = gotoStepAtEdge = stepper->getCurrentPosition();
    gotoStartEnc = encoderFedPos;
    gotoLastPosMs = gotoLastEncMoveMs = gotoLastUpdMs = millis();
    gotoCmdHz = gotoProfileHz();
    currentDynamicSpeed = gotoCmdHz;
    stepper->setAcceleration(GOTOPOS_ACCEL);
    stepper->setSpeedInHz(gotoCmdHz);
    if (fwd) stepper->runForward(); else stepper->runBackward();
    Serial.print("-> GOTOPOS a frenata uniforme, partenza a ");
    Serial.print(gotoCmdHz);
    Serial.println(" Hz");

    sendStatus();
    return;
  }
  
  // SETHZ:<hz> — dynamic scan speed adjustment sent by master closed-loop controller.
  // Only applied during SCAN; ignored in other modes.
  if (strncmp(command, "SETHZ:", 6) == 0) {
    uint32_t newHz = (uint32_t)atol(command + 6);
    if (mode == SCAN && newHz >= 200 && newHz <= 3000) {
      stepper->setSpeedInHz(newHz);
      currentDynamicSpeed = newHz;
      Serial.print("SETHZ: ");
      Serial.println(newHz);
    }
    return;
  }

  // Comando non riconosciuto
  Serial.print("Comando sconosciuto: ");
  Serial.println(command);
  sendStatus();
}

void receiveData() {
  while (SerialMaster.available()) {
    char ch = SerialMaster.read();
    uartRxBytes++;
    if (ch == '\r') continue;
    
    if (ch == '\n') {
      uartRxLines++;
      rxBuffer[rxLen] = '\0';
      if (rxLen > 0) {
        processCommand(rxBuffer);
      }
      rxLen = 0;
      continue;
    }
    
    if (rxLen < sizeof(rxBuffer) - 1) {
      rxBuffer[rxLen++] = ch;
    } else {
      // Buffer overflow, reset
      rxLen = 0;
    }
  }
}

void setupDiagnosticsServer() {
  wifiManager.setConfigPortalTimeout(180);
  bool connected = wifiManager.autoConnect("RazorGauge_Slave_Setup", "12345678");
  if (!connected) {
    Serial.println("Wi-Fi diagnostics unavailable; motor controller remains active.");
    return;
  }

  diagServer.on("/", HTTP_GET, []() {
    diagServer.send(200, "text/plain",
                    "RazorGauge slave diagnostics: open /diag for JSON.");
  });
  diagServer.on("/diag", HTTP_GET, []() {
    String json = "{\"firmware\":\"" + String(FIRMWARE_VERSION) +
                  "\",\"build\":\"" + String(FIRMWARE_DATE) +
                  "\",\"ip\":\"" + WiFi.localIP().toString() +
                  "\",\"mode\":\"" + String(modeToString(mode)) +
                  "\",\"direction\":\"" + String(fwd ? "FWD" : "BWD") +
                  "\",\"rxBytes\":" + String(uartRxBytes) +
                  ",\"rxLines\":" + String(uartRxLines) +
                  ",\"rxCommands\":" + String(uartRxCommands) +
                  ",\"lastControl\":\"" + uartLastControlCommand +
                  "\",\"lastCommandAgeMs\":" +
                  String(uartLastCommandAt == 0 ? -1L : (long)(millis() - uartLastCommandAt)) + "}";
    diagServer.send(200, "application/json", json);
  });
  diagServer.on("/rx_test", HTTP_GET, []() {
    rxDiagnosticMode = true;
    if (mode != STOPPED || stepper->isRunning()) {
      stepper->forceStop();
      mode = STOPPED;
      posActive = false;
      currentDynamicSpeed = 0;
      encoderPosReceived = false;
    }

    SerialMaster.end();
    pinMode(UART_RX, INPUT_PULLUP);
    delay(20);
    uint8_t highSamples = 0;
    constexpr uint8_t sampleCount = 20;
    for (uint8_t i = 0; i < sampleCount; i++) {
      highSamples += digitalRead(UART_RX) == HIGH ? 1 : 0;
      delay(1);
    }
    SerialMaster.begin(115200, SERIAL_8N1, UART_RX, UART_TX);

    const bool pulledHigh = highSamples == sampleCount;
    String json = "{\"pin\":\"RX2/GPIO16\",\"motorStopped\":true,\"samples\":" +
                  String(sampleCount) + ",\"highSamples\":" +
                  String(highSamples) + ",\"result\":\"" +
                  String(pulledHigh ? "HIGH" : "LOW") + "\"}";
    diagServer.send(200, "application/json", json);
  });
  diagServer.begin();
  Serial.print("Slave diagnostics: http://");
  Serial.print(WiFi.localIP());
  Serial.println("/diag");
}

// -----------------------------
// Button handling
void handleButtons() {
  if (mode == GOTOPOS) return;  // FW-05: ignore buttons during GOTOPOS to prevent isGoToActive lock
  unsigned long now = millis();
  
  // Pulsante SCAN
  if (isButtonPressed(BTN_SCAN) && (now - lastDebounceScan) > DEBOUNCE_MS) {
    if (mode == SCAN) {
      stopMotion();
    } else {
      startMotion(SCAN_DIR_FWD, SCAN_HZ, SCAN);
    }
    lastDebounceScan = now;
    sendStatus();
    Serial.println("Pulsante SCAN premuto");
  }
  
  // Pulsante FAST_S (stessa direzione)
  if (isButtonPressed(BTN_FAST_S) && (now - lastDebounceFastS) > DEBOUNCE_MS) {
    if (mode == FAST_S) {
      stopMotion();
    } else {
      startMotion(SCAN_DIR_FWD, FAST_HZ, FAST_S);
    }
    lastDebounceFastS = now;
    sendStatus();
    Serial.println("Pulsante FAST_S premuto");
  }
  
  // Pulsante FAST_O (direzione opposta)
  if (isButtonPressed(BTN_FAST_O) && (now - lastDebounceFastO) > DEBOUNCE_MS) {
    if (mode == FAST_O) {
      stopMotion();
    } else {
      startMotion(!SCAN_DIR_FWD, FAST_HZ, FAST_O);
    }
    lastDebounceFastO = now;
    sendStatus();
    Serial.println("Pulsante FAST_O premuto");
  }
}

// -----------------------------
// Setup
void setup() {
  // Serial console per debug
  Serial.begin(115200);
  
  // UART per comunicazione con master
  SerialMaster.begin(115200, SERIAL_8N1, UART_RX, UART_TX);
  
  // Configura pulsanti
  pinMode(BTN_SCAN, INPUT_PULLUP);
  pinMode(BTN_FAST_S, INPUT_PULLUP);
  pinMode(BTN_FAST_O, INPUT);         // GPIO34: solo ingresso, nessuna pull-up interna (evita l'errore di pinMode); pull-up 10k sulla scheda
  
  // Inizializza stepper
  engine.init();
  stepper = engine.stepperConnectToPin(PUL_PIN);
  
  if (!stepper) {
    Serial.println("ERRORE: Impossibile inizializzare lo stepper!");
    while (1) {
      delay(1000);
    }
  }
  
  stepper->setDirectionPin(DIR_PIN);
  stepper->setEnablePin(ENA_PIN);
  stepper->setAutoEnable(true);
  
  // Imposta posizione iniziale a 0
  stepper->setCurrentPosition(0);
  
  // Ferma motore all'avvio
  stopMotion();
  
  // Invia stato iniziale
  sendStatus();
  
  // Stampa informazioni di avvio
  Serial.println("========================================");
  Serial.println("=== SLAVE CONTROLLO MOTORE ===");
  Serial.print("Versione: ");
  Serial.println(FIRMWARE_VERSION);
  Serial.print("Data: ");
  Serial.println(FIRMWARE_DATE);
  Serial.print("Caratteristiche: ");
  Serial.println(FIRMWARE_FEATURES);
  Serial.println("========================================");
  Serial.println("Comandi disponibili:");
  Serial.println("  SCAN           - Avvia scansione (velocità lenta)");
  Serial.println("  STOP           - Ferma motore");
  Serial.println("  FAST_S         - Avanti veloce (stessa direzione)");
  Serial.println("  FAST_O         - Indietro veloce (direzione opposta)");
  Serial.println("  STATUS?        - Richiedi stato");
  Serial.println("  GOTOPOS:cm:max_hz:dir - Vai a posizione");
  Serial.println("    Esempio: GOTOPOS:150:12000:F");
  Serial.println("========================================");
  setupDiagnosticsServer();
}

// -----------------------------
// Main loop
void loop() {
  // Gestione comunicazione UART
  receiveData();
  transmitPending();
  diagServer.handleClient();
  
  // Gestione movimento GOTOPOS
  if (mode == GOTOPOS && posActive) {
    checkPositionReached();
    if (mode == GOTOPOS) gotoUpdate();   // 0.6.12: velocita' dal profilo di frenata + sicurezze

    // Monitoraggio posizione per debug (ogni 500ms)
    unsigned long now = millis();
    if (now - lastPosCheck > 500) {
      lastPosCheck = now;
      if (encoderPosReceived && encoderFedPos != lastPos) {
        lastPos = encoderFedPos;
        int32_t remaining = getDistanceToGo();
        Serial.print("Encoder pos: ");
        Serial.print(encoderFedPos);
        Serial.print(" passi, rimanenti: ");
        Serial.println(remaining);
      }
    }
  }
  
  // Gestione pulsanti fisici
  if (!rxDiagnosticMode) handleButtons();
  
  // Piccolo delay per non sovraccaricare la CPU
  delay(1);
}
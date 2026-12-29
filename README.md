# YourLittleFriend 🤖
![Project Logo](https://i.postimg.cc/nLwcdMWd/210751.jpg)

<a href="https://buildforpeople.dev/p/yourlittlefriend"><picture><source media="(prefers-color-scheme: dark)" srcset="https://buildforpeople.dev/badge/yourlittlefriend.svg"><img src="https://buildforpeople.dev/badge/yourlittlefriend.svg?theme=light" alt="Listed on BuildForPeople" width="190" height="36"></picture></a> [![YourLittleFriend website](badge.svg)](https://andreche42.github.io/yourlittlefriend/) ![utenti](https://counter.yourlittlefriend.workers.dev/badge.svg) ![AGPLV3 License](https://img.shields.io/badge/License-AGPL_v3-blue.svg) ![Ollama](https://img.shields.io/badge/ollama-%23000000.svg?style=flat&logo=ollama&logoColor=white) ![C#](https://img.shields.io/badge/C%23-239120?style=flat&logo=unity&logoColor=purple)
![Windows](https://img.shields.io/badge/Windows-11-59bdff?style=flat&logo=windows&logoColor=white) ![Windows](https://img.shields.io/badge/Windows-10-0078D6?style=flat&logo=windows&logoColor=white)

YourLittleFriend è un piccolo amico nel notch del pc o in una bolla (windows). si apre quando ci passi sopra col mouse.

English translation: [README-english.md](https://github.com/andreche42/yourlittlefriend/blob/main/README-english.md)

- **home**: saluto + meteo; se parte una canzone mostra copertina, titolo, controlli e i colori seguono la copertina
- **chat**: parli con un llm sul tuo pc (ollama) oppure con il servizio che vuoi, usando la tua chiave api (openai, gemini, claude, nvidia, groq...): può anche controllare il pc
- **+**: trascina un file, scrivi cosa farne e ti risponde (per ora solo con IA online)
- **portafile** (il "portabicchieri", la scheda con la vaschetta): trascina sul notch file o testo e restano lì, ordinati in caselle (icona o miniatura per i file, un pezzo di testo per il testo). li puoi ritrascinare dove vuoi, anche dopo aver riavviato il pc. doppio click apre il file o copia il testo, ✕ toglie un elemento, 🗑 svuota tutto. i file non vengono copiati: il portafile ricorda solo dove stanno. mentre ti avvicini l'omino spalanca la bocca, e quando lasci il file lo mangia e mastica
- le risposte arrivano in tempo reale, parola per parola, con un effetto "fumo" che si dirada (stile imessage)
- l'omino è animato: sbatte gli occhi, va a spasso nel notch, lavora (puntini e occhi che leggono) mentre l'ia risponde, sorride quando ha finito (o quando apri il notch) e balla se c'è musica
- **calcolatrice** con cronologia (si salva): scrivi l'espressione e vedi il risultato mentre scrivi, Invio lo salva. conosce + − × ÷ ^ % !, parentesi, pi, e, ans (l'ultimo risultato), sqrt, sin, cos, tan, ln, log, abs, round... e gradi/radianti. se il risultato è 67 o 69 l'omino mette gli occhiali da sole e fa il pollice in su 😎👍
- **traduttore** con DeepL e/o LibreTranslate: metti la chiave (o l'indirizzo del server) dalle impostazioni, scegli le lingue e premi Invio
- **wikipedia**: scrivi una cosa e ti esce titolo, descrizione, riassunto e foto; scorri in basso per leggere tutto l'articolo
- **forma a bolla**: dalle impostazioni puoi sostituire il notch con una bolla volante che galleggia, si gonfia quando ci passi sopra e fa un'onda mentre l'ia lavora. un clic la apre e con Ctrl + rotella la ridimensioni
- **pannello espandibile**: col pulsante ⤢ in alto il pannello diventa molto più grande (con la stessa animazione del notch) e lo regoli trascinando l'angolo in basso a destra: si ricorda la misura. la calcolatrice e Wikipedia si espandono da sole; la chat la espandi tu
- **sposta dove vuoi**: tieni premuto in uno spazio vuoto (anche sul pannello aperto o sull'omino) e trascina: notch, pannello e bolla si spostano e si ricordano dove li hai lasciati, anche dopo aver riacceso il pc. il notch si attacca da solo al centro e al bordo alto dello schermo; se lo stacchi diventa una pillola col suo contorno. per riportarlo a posto: clic destro → *Riporta in posizione* (o dalle impostazioni)
- **lente di ingrandimento**: doppio clic sull'omino (o sulla bolla) e diventa una lente che segue il cursore e ingrandisce l'app, che resta aperta e visibile, insieme a quello che c'è dietro (rotella = ingrandimento). tenendo premuto il pulsante sottolinei in giallo, doppio clic o clic destro per toglierla. colore, dimensione e zoom si cambiano dalle impostazioni. su schermate protette (richieste di permessi di windows) la lente non può vedere
- **wikipedia** con galleria: oltre alla foto principale vedi le altre immagini dell'articolo
- **ogni funzione si accende e si spegne** dalle impostazioni, tranne la home
- **meteo**: nella home trovi un widget con icona animata (sole che gira, pioggia, neve, lampi...), temperatura, descrizione, minima e massima. l'omino reagisce al tempo: con il sole mette gli occhiali da sole, con la pioggia apre l'ombrello (e con vento forte vola via appeso all'ombrello), col temporale trema dalla paura, quando è nuvoloso fa spallucce ("boh"), con neve o freddo mette la sciarpa, di notte dorme
- **ricerca sul web**: se chiedi una notizia o qualcosa che non sa, l'ia cerca da sola su internet (duckduckgo, con wikipedia come riserva) e risponde in base ai risultati, senza chiederti conferma. google non permette di leggere i suoi risultati in modo affidabile, per questo non si usa. si può spegnere dalle impostazioni
- **aspetto**: dalle impostazioni scegli un tema (notte, giorno, oceano, tramonto, foresta, caramella, più il Natale in inverno), il colore principale, il colore dell'omino (anche in esadecimale), la trasparenza e un contorno colorato per il notch. cambia tutto al volo e se annulli torna com'era
- **tema di Natale**: edizione limitata che compare tra i temi dal 1 dicembre al 6 gennaio. sfondo verde scuro, colore acceso rosso, testo bianco caldo e il cappellino da Babbo Natale sull'omino. il 7 gennaio, se è ancora selezionato, l'app torna da sola a Notte
- **aggiornamenti**: qualche minuto dopo l'avvio l'app controlla da sola se c'è una versione nuova (pallino rosso sull'omino, e ti chiede se aggiornare). scarica, verifica il file e si aggiorna in silenzio, poi riparte. si può spegnere dalle impostazioni
- **cosa c'è di nuovo**: quando l'app riparte dopo un aggiornamento si apre da sola una finestrella con tutto quello che è cambiato in questa versione, preso dalle note della release e mostrato solo nella lingua che hai scelto
- **contami** (solo se vuoi): alla fine del primo avvio, o dopo un aggiornamento, l'app ti chiede se vuoi essere contato tra chi la usa. se dici sì manda al contatore un codice inventato a caso, e nient'altro: niente nome, versione o informazioni sul pc. il numero si vede sul sito e qui in alto. lo accendi e lo spegni quando vuoi da impostazioni → *info e aggiornamenti*, e se lo spegni vieni tolto dal conteggio
- **non disturbare**: dal menu del tasto destro (o dal ⚙) attivi “non disturbare”: niente ballo, niente emozioni del meteo, niente reazioni e niente ascolto della musica. l'omino resta fermo e sbatte solo le palpebre; nemmeno trofei e promemoria si fanno sentire: quando lo togli torna tutto come prima e, se nel frattempo è arrivato qualcosa, ti chiede se vuoi vederlo
- **trofei**: 24, ognuno con la sua icona, si prendono usando l'app (alcuni sono segreti). li vedi da tasto destro (o ⚙) → *Trofei*. quando ne prendi uno arriva una notifica di windows e l'omino festeggia; sei trofei regalano un accessorio da fargli indossare. si possono spegnere dalle impostazioni
- **esporta e importa i dati**: dalle impostazioni (Generale) salvi impostazioni, trofei, promemoria, portafile e calcoli in un solo file .zip, da tenere o da portare su un altro pc. le chiavi API restano fuori, a meno che non lo chieda tu
- **reazioni di sistema**: l'omino si accorge se la cpu scalda troppo o se la batteria è scarica. col notch chiuso vedi solo un simbollino (🔥 o 🔋); quando lo apri fa l'animazione per un paio di secondi e poi torna normale. la batteria la legge windows senza permessi; per la **temperatura della cpu** l'app prova prima i sensori del pc e poi la zona termica di windows (che si legge senza permessi); se nessuna delle due risponde usa il **carico della cpu**: la reazione c'è lo stesso, ma è una stima. la libreria dei sensori è già dentro l'installer, non serve scaricare niente e non serve essere amministratore
- **microfono**: accanto alle caselle di scrittura (chat, +, wikipedia, traduttore) c'è un microfonino: premi, parla, il testo compare nel campo. usa il riconoscimento vocale di windows (serve la lingua installata) e non resta mai in ascolto da solo
- **clipboard nel portafile**: quello che copi finisce nel portafile come una casella: il testo così com'è, le immagini come miniatura. doppio clic la ricopia. le copie che i gestori di password chiedono di non registrare restano fuori
- **scadenza del portafile**: dalle impostazioni scegli se portafile e clipboard si svuotano dopo 24 ore, 7 giorni o 30 giorni
- **promemoria**: vale per qualsiasi cosa, non solo per le chiamate: "ricordami alle 18 di chiamare mamma", "ricordami di prendere le medicine alle 8", "ricordami fra 20 minuti di buttare la spazzatura". all'ora giusta suona una suoneria vera e sul notch (o sulla bolla) vibra una campanellina, senza aprirsi da solo: appena lo apri la suoneria smette e in chat trovi scritto il promemoria. se non lo apri, dopo circa un minuto smette di suonare ma la campanellina resta. nelle impostazioni (Promemoria) scegli fra sei suonerie e le ascolti, oppure torni al modo di prima (suono di windows e si apre da solo); se l'ora di oggi è già passata lo mette per domani. restano anche se chiudi e riapri l'app
- **altre azioni dalla chat**: wifi (stato, accendi, spegni), bluetooth e modalità aereo, uno screenshot che finisce nel portafile, aprire una cartella o un file anche solo col nome (li cerca fra quelli recenti)
- tasto destro (o ⚙) per uscire

## cosa può fare dalla chat

- volume (imposta, alza/abbassa, muta), play/pausa/avanti/indietro
- apre **qualsiasi app installata**: basta il nome che ha nel menu start (calcolatrice, steam, visual studio code, whatsapp...), la cerca nei collegamenti e nel registro di windows. cerca anche su google, blocca/sospende/iberna/spegne/riavvia il pc
- promemoria per qualunque cosa: "ricordami alle 18 di chiamare mamma", "ricordami di prendere le medicine alle 8", "ricordami fra 20 minuti di buttare la spazzatura"
- vedere i promemoria in sospeso: "che promemoria ho?"
- annullare un promemoria: "annulla il promemoria di chiamare mamma", "togli tutti i promemoria" (chiede conferma nel popup, con il numero aggiornato in quel momento, e aggiorna la campanella)
- wifi (stato, accendi, spegni), bluetooth e modalità aereo
- screenshot (finisce nel portafile) e apertura di una cartella o di un file, anche solo col nome: li cerca fra i file recenti

le azioni sensibili (aprire app, browser, spegnimento ecc.) chiedono prima conferma con un popup che mostra i passaggi.
i file trascinati nella scheda + vengono letti ma non possono far partire azioni.


## installazione (consigliata)
scarica `YourLittleFriend-setup-x.y.z.exe` dalle [release](../../releases) e avvialo. non servono permessi di amministratore e non devi installare .net.

1. scegli la lingua (italiano / english)
2. scegli la cartella (di base `AppData\Roaming\yourlittlefriend`)
3. scegli se farlo partire all'avvio del pc
4. scegli se creare l'icona sul desktop (c'è anche nel menu start)

**aggiornare**: non devi fare niente. qualche minuto dopo l'avvio l'app controlla se c'è una versione nuova e, se c'è, mette un pallino rosso sull'omino: apri il notch e ti chiede se vuoi aggiornare. se dici sì scarica, controlla l'integrità del file, si installa in silenzio e riparte da sola, tenendo impostazioni e portafile. puoi anche scaricare il nuovo installer e avviarlo a mano, senza disinstallare niente: chiude da solo l'app aperta, si installa sopra la versione vecchia (stessa cartella), ricorda se avevi l'avvio automatico e non tocca i tuoi dati. se per sbaglio provi a installare una versione più vecchia di quella che hai, ti avvisa.

al primo avvio l'app ti chiede:

1. il tuo **nome**
2. se vuoi **importare i dati** che avevi esportato (il file .zip): in quel caso ha già tutto e le altre domande non te le fa
3. la tua **città** per il meteo (puoi saltare)
4. l'**ia**: l'installazione guidata controlla subito se ollama è già installato e quali modelli hai già: se ne trovi uno che ti va bene lo usi al volo, senza scaricare niente. altrimenti scarica da sola ollama (senza lasciare finestre aperte) e il modello. puoi usare il modello consigliato oppure scriverne uno tuo: l'app controlla se il tuo pc (ram e spazio su disco) ce la fa. puoi anche saltare e farlo dopo
5. se vuoi **essere contato** tra le persone che la usano (anonimo, puoi dire di no)

nelle impostazioni c'è anche la sezione **Ollama**: vedi se è acceso, lo avvii o lo fermi (con barra di progresso mentre parte), vedi lo stato del modello in uso (installato / in memoria), carichi il modello in memoria per avere subito la prima risposta e scarichi dalla memoria i modelli attivi. si aggiorna da sola ogni due secondi.

tutto si cambia dalle **impostazioni** (⚙ → impostazioni): nome, città, lingua, modello, avvio automatico e il pulsante per **disinstallare**. i dati stanno in `%APPDATA%\yourlittlefriend\settings.json`.

## avvio da sorgente (solo per esperti)
scarica lo zip completo da github, estrailo in una cartella a piacimento. avvia powershell su quella cartella. dopodichè esegui:
```dotnet run --project app```
*serve il [.net 8 sdk](https://dotnet.microsoft.com/download) su windows 10/11.

## creare una release (per chi mantiene il progetto)
l'installer si costruisce con github actions (`.github/workflows/build.yml`, usa [inno setup](https://jrsoftware.org/isinfo.php) con `installer/yourlittlefriend.iss`).
ogni pull request produce l'installer come artifact per provarlo. per pubblicare una release basta un tag:

    git tag 1.1.3
    git push origin 1.1.3

il tag può avere o no la "v" davanti. se crei la release a mano da github, la build allega da sola l'installer (con la versione giusta) senza toccare titolo e note. un tag con il trattino (`-beta`) creato dalla build esce come **pre-release**. la versione compare nelle impostazioni, in "info e aggiornamenti".

## il contatore delle persone (per chi mantiene il progetto)
sta nella cartella `counter` e gira gratis su [cloudflare workers](https://developers.cloudflare.com/workers/). tiene solo i codici casuali di chi ha detto sì e dà il numero al sito (`/persone`) e al badge (`/badge.svg`). per provarlo sul tuo pc: `npx wrangler dev` dentro quella cartella.

## ❤️‍🩹 Aiutaci
hai suggerimenti o consigli? sbizzarrisciti! apri un issue su questa repo e dicci tutto. faremmo il possibile per portare le tue idee in vita. se sai programmare (anche usando agenti AI) apri una pull request (PR)


## roadmap

### lettura immagini e OCR da llm locale
incolla un immagine e la LLM locale leggerà l'immagine per OCR o guarderà l'immagine e i dettagli. (in sviluppo) (per ora funziona solo con ia online)

### timer di windows
quando c'è un timer di windows in corso l'omino lo mostra e ti avvisa quando scade, oltre al suono di windows.

---

## guide
### chiave api deepl
seguite questa guida: [guida api key deepl](https://support.deepl.com/hc/en-us/articles/360020695820-API-key-for-DeepL-API),
quando vi chiede per il piano premete su quello free, vi chiederà nome cognome e indirizzo ma potete anche mettere informazioni fittizie,
poi vai sulla notch (o bolla) > tasto destro > impostazioni > traduttore e metti la chiave in "Chiave API di DeepL", poi riavvia l'app.

### llm locale (ollama)
l'installazione di ollama e del modello è guidata dall'app (primo avvio o impostazioni). se vuoi farlo a mano: installa ollama e poi `ollama pull <modello>`; il modello si sceglie dalle impostazioni. si può anche fermare/stoppare quando non lo usate dalle impostazioni

### la tua ia con la tua chiave (byollm)
dalle impostazioni → **intelligenza artificiale** scegli *online con la mia chiave* e incolli la chiave del servizio che usi: openai, claude, gemini, nvidia, groq, mistral, deepseek, grok, openrouter, together, cerebras, fireworks. con **altro** metti l'indirizzo di qualunque servizio che parli la lingua di openai (va bene anche un altro programma sul tuo pc, tipo lm studio). **carica i modelli** chiede al servizio quali ci sono con la tua chiave, **prova** fa una domanda piccolissima e ti dice subito se funziona. la chiave resta nel file delle impostazioni sul tuo pc e la usa solo l'app, per parlare con il servizio che hai scelto.

## 1\. Întrebarea

10 — Ce prag de scor separă întrebările cu și fără răspuns? (Date: `regulament.md` și toate cele 40 de întrebări din `eval_regulament.json`; configurații: C1 = prag `0.50`, C2 = prag `0.45`, C3 = prag `0.55`; măsuri: precizie și recall.)

## 2\. Rezultatele

|Configurația|Rezultate|
|-|-|
|C1 (prag 0.50)|Precision = 0.8966, Recall = 0.8667 (TP = 26, FP = 3, FN = 4, TN = 7)|
|C2 (prag 0.45)|Precision = 0.7714, Recall = 0.9000 (TP = 27, FP = 8, FN = 3, TN = 2)|
|C3 (prag 0.55)|Precision = 0.9583, Recall = 0.7667 (TP = 23, FP = 1, FN = 7, TN = 9)|

## 3\. Concluzia și implementarea

* Configurația aleasă: `C1 (prag 0.50)` · de ce: `Oferă cel mai bun echilibru între precizie (0.8966) și recall (0.8667) pe cele 40 de întrebări: pragul 0.45 (C2) lasă prea multe întrebări fără răspuns să treacă (FP = 8, precizie 0.7714), iar pragul 0.55 (C3) respinge prea multe întrebări valide din regulament (FN = 7, recall 0.7667).`
* Unde este implementată în aplicație: `Endpoint-ul POST /api/ask în fișierul Biblioteca/Controllers/ApiAskController.cs, care folosește pragul câștigător 0.50 și întoarce răspunsul sau refuzul, scorul TopScore, pragul aplicat și sursele.`

## 4\. Folosirea AI

* Instrumente folosite: `AI assistant`
* La ce pași: `Implementarea endpoint-ului /api/ask, rularea evaluării pe cele 3 praguri de scor și redactarea raportului RAPORT.md.`
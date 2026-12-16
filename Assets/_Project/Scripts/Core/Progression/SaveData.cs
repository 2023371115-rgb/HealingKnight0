using System;
using System.Collections.Generic;

namespace HealingKnight.Core.Progression
{
    /// <summary>Lo que se guarda en disco. Se serializa con JsonUtility.</summary>
    [Serializable]
    public class SaveData
    {
        public const int CurrentVersion = 1;

        public int version = CurrentVersion;
        public string creador = Firma.Creador;
        public string sello = Firma.SelloCodificado;
        public bool prologueSeen;
        public int learnedPractice;
        /// <summary>Ya se mostró el FINAL (los cuatro sistemas desinfectados).</summary>
        public bool endingSeen;
        /// <summary>Ya se mostró la ALERTA del Paciente 000 (se abrió el jefe final al terminar los cuatro sistemas).</summary>
        public bool finalAlertSeen;
        /// <summary>Ya se mostró el FINAL VERDADERO (venciste al Paciente 000) con sus créditos.</summary>
        public bool finalEndingSeen;
        public List<string> completedLevels = new List<string>();
        public List<string> formulas = new List<string>();
        public List<string> secrets = new List<string>();
        /// <summary>Bestiario: patógenos que ya viste (se desbloquea su ficha) y los que ya derrotaste.</summary>
        public List<string> seenPathogens = new List<string>();
        public List<string> defeatedPathogens = new List<string>();
        /// <summary>Conversaciones de los jefes que ya se vieron completas (las presentaciones no se repiten enteras).</summary>
        public List<string> seenDialogues = new List<string>();

        public bool HasSeenDialogue(string id) => seenDialogues != null && !string.IsNullOrEmpty(id) && seenDialogues.Contains(id);

        /// <summary>Marca una conversación como vista. Devuelve true si es la primera vez.</summary>
        public bool MarkDialogueSeen(string id)
        {
            if (string.IsNullOrEmpty(id)) return false;
            if (seenDialogues == null) seenDialogues = new List<string>();
            if (seenDialogues.Contains(id)) return false;
            seenDialogues.Add(id);
            return true;
        }

        /// <summary>
        /// Niveles en los que ya entraste alguna vez. El mapa marca "¡NUEVO!" a un nivel secreto desbloqueado mientras
        /// no esté aquí. (Partidas viejas: la lista llega vacía y no pasa nada.)
        /// </summary>
        public List<string> visitedLevels = new List<string>();

        public bool HasVisited(string levelId) => visitedLevels != null && !string.IsNullOrEmpty(levelId) && visitedLevels.Contains(levelId);

        /// <summary>Marca el nivel como visitado. Devuelve true si es la primera vez.</summary>
        public bool MarkVisited(string levelId)
        {
            if (string.IsNullOrEmpty(levelId)) return false;
            if (visitedLevels == null) visitedLevels = new List<string>();
            if (visitedLevels.Contains(levelId)) return false;
            visitedLevels.Add(levelId);
            return true;
        }

        // Reservado por si después se agregan estrellas o puntaje por nivel.
        public List<LevelRecord> records = new List<LevelRecord>();

        public int BestScore(string levelId)
        {
            if (records == null || string.IsNullOrEmpty(levelId)) return 0;
            foreach (LevelRecord r in records)
                if (r != null && r.levelId == levelId) return r.bestScore;
            return 0;
        }

        /// <summary>Guarda el puntaje si es el mejor de ese nivel. Devuelve true si fue récord.</summary>
        public bool RecordScore(string levelId, int score)
        {
            if (string.IsNullOrEmpty(levelId)) return false;
            if (records == null) records = new List<LevelRecord>();
            foreach (LevelRecord r in records)
            {
                if (r == null || r.levelId != levelId) continue;
                if (score <= r.bestScore) return false;
                r.bestScore = score;
                return true;
            }
            records.Add(new LevelRecord { levelId = levelId, bestScore = score });
            return score > 0;
        }

        /// <summary>Mejor tiempo del nivel en segundos (0 = todavía no hay).</summary>
        public float BestTime(string levelId)
        {
            if (records == null || string.IsNullOrEmpty(levelId)) return 0f;
            foreach (LevelRecord r in records)
                if (r != null && r.levelId == levelId) return r.bestTime;
            return 0f;
        }

        /// <summary>Guarda el tiempo si es el mejor de ese nivel (CONTRARRELOJ). Devuelve true si fue récord.</summary>
        public bool RecordTime(string levelId, float seconds)
        {
            if (string.IsNullOrEmpty(levelId) || seconds <= 0f) return false;
            if (records == null) records = new List<LevelRecord>();
            foreach (LevelRecord r in records)
            {
                if (r == null || r.levelId != levelId) continue;
                if (r.bestTime > 0f && seconds >= r.bestTime) return false;
                r.bestTime = seconds;
                return true;
            }
            records.Add(new LevelRecord { levelId = levelId, bestTime = seconds });
            return true;
        }

        public int TotalBestScore()
        {
            int total = 0;
            if (records != null) foreach (LevelRecord r in records) if (r != null) total += r.bestScore;
            return total;
        }

        public bool IsLevelCompleted(string levelId)
        {
            return !string.IsNullOrEmpty(levelId) && completedLevels.Contains(levelId);
        }

        public void MarkLevelCompleted(string levelId)
        {
            if (!string.IsNullOrEmpty(levelId) && !completedLevels.Contains(levelId))
                completedLevels.Add(levelId);
        }

        public bool HasSecret(string secretId)
        {
            return !string.IsNullOrEmpty(secretId) && secrets != null && secrets.Contains(secretId);
        }

        /// <summary>Devuelve true si es la primera vez que se encuentra.</summary>
        public bool AddSecret(string secretId)
        {
            if (string.IsNullOrEmpty(secretId)) return false;
            if (secrets == null) secrets = new List<string>();
            if (secrets.Contains(secretId)) return false;
            secrets.Add(secretId);
            return true;
        }

        public bool HasSeen(string id) => !string.IsNullOrEmpty(id) && seenPathogens != null && seenPathogens.Contains(id);
        public bool HasDefeated(string id) => !string.IsNullOrEmpty(id) && defeatedPathogens != null && defeatedPathogens.Contains(id);

        /// <summary>Devuelve true si es la primera vez que se ve.</summary>
        public bool AddSeen(string id)
        {
            if (string.IsNullOrEmpty(id)) return false;
            if (seenPathogens == null) seenPathogens = new List<string>();
            if (seenPathogens.Contains(id)) return false;
            seenPathogens.Add(id);
            return true;
        }

        public bool AddDefeated(string id)
        {
            if (string.IsNullOrEmpty(id)) return false;
            if (defeatedPathogens == null) defeatedPathogens = new List<string>();
            if (defeatedPathogens.Contains(id)) return false;
            defeatedPathogens.Add(id);
            return true;
        }

        public void AddFormula(string systemId)
        {
            if (!string.IsNullOrEmpty(systemId) && !formulas.Contains(systemId))
                formulas.Add(systemId);
        }
    }

    [Serializable]
    public class LevelRecord
    {
        public string levelId;
        public float bestTime;
        public int stars;
        /// <summary>Mejor puntaje en ese nivel.</summary>
        public int bestScore;
    }
}

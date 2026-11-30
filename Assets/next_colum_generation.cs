using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

// Règles de succession des colonnes (étape 1 du plan).
// Un niveau est une suite de colonnes posées de gauche à droite.
// Ce script dit quelles colonnes ont le droit de se suivre.
// La génération elle-même viendra à l'étape 2.
public class next_colum_generation : MonoBehaviour
{
    public Sprite[] colonnes;

    // Numéros des colonnes : les mêmes que dans brouillon_regle_succession_colonnes.txt
    public const int DEBUT_SOL_1 = 0;
    public const int CONTINU_SOL_1 = 1;
    public const int FIN_SOL_1 = 2;
    public const int PASSAGE_SOL_1_2 = 3;
    public const int CONTINU_SOL_2 = 4;
    public const int PASSAGE_SOL_2_1 = 5;
    public const int PASSAGE_SOL_1_3 = 6;
    public const int CONTINU_SOL_3 = 7;
    public const int PASSAGE_SOL_3_1 = 8;
    public const int PASSAGE_SOL_2_3 = 9;
    public const int PASSAGE_SOL_3_2 = 10;
    public const int DEBUT_SOL_2 = 11;
    public const int FIN_SOL_2 = 12;
    public const int DEBUT_SOL_3 = 13;
    public const int FIN_SOL_3 = 14;
    public const int COLONNE_SOL_1 = 15;
    public const int VIDE = 16;

    public const int NB_COLONNES = 17;

    // Valeur utilisée quand la colonne n-2 n'existe pas (début du niveau)
    public const int AUCUNE = -1;

    public static readonly string[] noms =
    {
        "debut_sol_1", "continu_sol_1", "fin_sol_1", "passage_sol_1_2",
        "continu_sol_2", "passage_sol_2_1", "passage_sol_1_3", "continu_sol_3",
        "passage_sol_3_1", "passage_sol_2_3", "passage_sol_3_2", "debut_sol_2",
        "fin_sol_2", "debut_sol_3", "fin_sol_3", "colonne_sol_1", "vide"
    };

    // succession[k] = les colonnes qui ont le droit de venir juste après la colonne k.
    // C'est la recopie du brouillon, en syntaxe C# 7.3 (celle d'Unity 2019).
    public static readonly int[][] succession = new int[][]
    {
        new int[] { 1, 2, 3, 6 },           // 0  debut_sol_1
        new int[] { 1, 2, 3, 6 },           // 1  continu_sol_1
        new int[] { 0, 11, 13, 15, 16 },    // 2  fin_sol_1
        new int[] { 4, 12 },                // 3  passage_sol_1_2
        new int[] { 4, 5, 9, 12 },          // 4  continu_sol_2
        new int[] { 1, 2 },                 // 5  passage_sol_2_1
        new int[] { 7, 14 },                // 6  passage_sol_1_3
        new int[] { 7, 8, 10, 14 },         // 7  continu_sol_3
        new int[] { 1, 2 },                 // 8  passage_sol_3_1
        new int[] { 7, 14 },                // 9  passage_sol_2_3
        new int[] { 4, 5, 9, 12 },          // 10 passage_sol_3_2
        new int[] { 4, 5, 9, 12 },          // 11 debut_sol_2
        new int[] { 0, 11, 13, 15, 16 },    // 12 fin_sol_2
        new int[] { 7, 8, 10, 14 },         // 13 debut_sol_3
        new int[] { 0, 11, 13, 15, 16 },    // 14 fin_sol_3
        new int[] { 16 },                   // 15 colonne_sol_1
        new int[] { 0, 11, 13, 15, 16 }     // 16 vide
    };

    // Dit si la colonne "candidat" peut être posée à la position n,
    // sachant les deux colonnes déjà posées avant elle :
    //   derniere     = colonne n-1
    //   avantDerniere = colonne n-2 (AUCUNE au début du niveau)
    // Remplace l'ancien tableau condition_n_moins_1.
    public static bool EstAutorise(int avantDerniere, int derniere, int candidat)
    {
        // 1) La table de succession doit l'autoriser.
        if (Array.IndexOf(succession[derniere], candidat) < 0)
        {
            return false;
        }

        // 2) Les conditions en plus.
        switch (candidat)
        {
            // Pas de vide après un vide : un trou fait au plus 1 colonne.
            // Pas de debut_sol_2 juste après un trou.
            case VIDE:
            case DEBUT_SOL_2:
                return derniere != VIDE;

            // debut_sol_3 seulement juste après fin_sol_2 ou fin_sol_3.
            case DEBUT_SOL_3:
                return derniere == FIN_SOL_2 || derniere == FIN_SOL_3;

            // Règle A : on ne monte du sol 1 au sol 3 d'un coup que juste après
            // une descente. La colonne n-1 est sur le sol 1 (debut_sol_1 ou
            // continu_sol_1, c'est la table qui le garantit) et la colonne n-2
            // doit être passage_sol_2_1 ou passage_sol_3_1 : ça forme une cuvette.
            case PASSAGE_SOL_1_3:
                return avantDerniere == PASSAGE_SOL_2_1 || avantDerniere == PASSAGE_SOL_3_1;

            default:
                return true;
        }
    }

    // Liste des colonnes autorisées à la position n.
    public static List<int> ColonnesAutorisees(int avantDerniere, int derniere)
    {
        List<int> resultat = new List<int>();
        for (int candidat = 0; candidat < NB_COLONNES; candidat++)
        {
            if (EstAutorise(avantDerniere, derniere, candidat))
            {
                resultat.Add(candidat);
            }
        }
        return resultat;
    }

    void Start()
    {
        VerifierRegles();
    }

    // Vérifications lancées au démarrage. Résultat dans la console d'Unity.
    public void VerifierRegles()
    {
        List<string> erreurs = new List<string>();

        string chemin = Path.Combine(Application.dataPath, "..", "brouillon_regle_succession_colonnes.txt");
        if (File.Exists(chemin))
        {
            erreurs.AddRange(ComparerAuBrouillon(File.ReadAllText(chemin)));
        }
        else
        {
            Debug.LogWarning("Brouillon introuvable, comparaison ignorée : " + chemin);
        }

        erreurs.AddRange(VerifierAccessibilite(DEBUT_SOL_1));

        if (erreurs.Count == 0)
        {
            Debug.Log("Règles OK : la table correspond au brouillon et les " + NB_COLONNES + " colonnes peuvent toutes apparaître.");
        }
        else
        {
            foreach (string erreur in erreurs)
            {
                Debug.LogError(erreur);
            }
        }
    }

    // Compare la table "succession" au brouillon texte.
    // Format du brouillon : une ligne "k;nom :" puis une ligne par successeur.
    public static List<string> ComparerAuBrouillon(string texte)
    {
        List<string> erreurs = new List<string>();
        Dictionary<int, List<int>> lu = new Dictionary<int, List<int>>();
        int courant = AUCUNE;

        foreach (string ligneBrute in texte.Split('\n'))
        {
            string ligne = ligneBrute.Trim();
            if (ligne.Length == 0)
            {
                continue;
            }

            int pointVirgule = ligne.IndexOf(';');
            if (pointVirgule > 0 && ligne.EndsWith(":"))
            {
                // Ligne de titre, par exemple "3;passage_sol_1_2 :"
                courant = int.Parse(ligne.Substring(0, pointVirgule));
                string nom = ligne.Substring(pointVirgule + 1).TrimEnd(':').Trim();
                if (courant < 0 || courant >= NB_COLONNES || noms[courant] != nom)
                {
                    erreurs.Add("Brouillon : le numéro " + courant + " devrait s'appeler " + nom);
                }
                lu[courant] = new List<int>();
            }
            else if (courant != AUCUNE)
            {
                // Ligne de successeur, par exemple "continu_sol_2"
                int numero = Array.IndexOf(noms, ligne);
                if (numero < 0)
                {
                    erreurs.Add("Brouillon : nom inconnu \"" + ligne + "\" sous " + noms[courant]);
                }
                else
                {
                    lu[courant].Add(numero);
                }
            }
        }

        for (int k = 0; k < NB_COLONNES; k++)
        {
            if (!lu.ContainsKey(k))
            {
                erreurs.Add("Brouillon : aucune règle pour " + noms[k]);
                continue;
            }
            List<int> attendu = new List<int>(lu[k]);
            List<int> code = new List<int>(succession[k]);
            attendu.Sort();
            code.Sort();
            if (string.Join(",", attendu) != string.Join(",", code))
            {
                erreurs.Add("Différence pour " + noms[k] + " : brouillon {" + string.Join(",", attendu)
                            + "}, code {" + string.Join(",", code) + "}");
            }
        }
        return erreurs;
    }

    // Parcourt toutes les suites possibles depuis la colonne "depart"
    // et signale les colonnes qui ne peuvent jamais apparaître.
    // On mémorise des paires (n-2, n-1) car les règles regardent deux colonnes en arrière.
    public static List<string> VerifierAccessibilite(int depart)
    {
        bool[] atteinte = new bool[NB_COLONNES];
        HashSet<int> vues = new HashSet<int>();
        Stack<int[]> aVisiter = new Stack<int[]>();

        atteinte[depart] = true;
        aVisiter.Push(new int[] { AUCUNE, depart });

        while (aVisiter.Count > 0)
        {
            int[] paire = aVisiter.Pop();
            foreach (int suivante in ColonnesAutorisees(paire[0], paire[1]))
            {
                int cle = paire[1] * NB_COLONNES + suivante;
                if (vues.Add(cle))
                {
                    atteinte[suivante] = true;
                    aVisiter.Push(new int[] { paire[1], suivante });
                }
            }
        }

        List<string> erreurs = new List<string>();
        for (int k = 0; k < NB_COLONNES; k++)
        {
            if (!atteinte[k])
            {
                erreurs.Add("La colonne " + noms[k] + " ne peut jamais apparaître en partant de " + noms[depart]);
            }
        }
        return erreurs;
    }
}

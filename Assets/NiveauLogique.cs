using System;
using System.Collections.Generic;
using System.Text;

// ---------------------------------------------------------------------------
// Partie "logique" du générateur : aucune dépendance à Unity.
// On y trouve :
//   1. la représentation d'un niveau (Niveau, Plateforme) ;
//   2. la génération d'un niveau jouable (méthode constructive) ;
//   3. la vérification qu'un niveau est jouable ;
//   4. la traduction d'un niveau en noms de tuiles de la palette meta_heur_palette ;
//   5. la fonction de note (fitness) ;
//   6. l'algorithme génétique (croisement, mutation, sélection).
// Le script GenerateurNiveaux.cs (posé sur l'objet Grid) appelle ces
// fonctions et dessine le résultat dans des Tilemaps.
// ---------------------------------------------------------------------------

// Une plateforme flottante : une ligne de tuiles posée au-dessus du sol.
public class Plateforme
{
    public int debut;     // colonne de la première tuile
    public int longueur;  // nombre de tuiles
    public int ligne;     // hauteur (0 = ligne du bas)

    public Plateforme Copie()
    {
        Plateforme p = new Plateforme();
        p.debut = debut;
        p.longueur = longueur;
        p.ligne = ligne;
        return p;
    }
}

// Un niveau = une hauteur de sol par colonne (0 = trou) + des plateformes.
public class Niveau
{
    public int[] hauteurs;
    public List<Plateforme> plateformes = new List<Plateforme>();

    // Remplis par la fonction de note
    public double note;
    public string detailNote = "";

    // D'où vient ce niveau (pour l'affichage) : "généré", "croisement", "mutation"
    public string origine = "généré";

    public int Longueur { get { return hauteurs.Length; } }
}

// Réglages de la génération (modifiables depuis l'Inspector d'Unity).
[Serializable]
public class ParametresGeneration
{
    public int longueur = 100;           // nombre de colonnes
    public int hauteur = 5;              // nombre de lignes de la grille
    public int zoneSureDebutFin = 3;     // colonnes plates au début et à la fin (départ/arrivée)
    public double probaTrou = 0.18;      // chance de commencer un trou
    public double probaMarche = 0.30;    // chance de monter ou descendre
    public double probaMarcheDouble = 0.35; // parmi les marches, part des marches de 2 cases
    public int largeurTrouMax = 3;       // trou le plus large (le joueur doit pouvoir sauter)
    public int longueurPlatMin = 3;      // longueur minimale d'un morceau de sol plat (3 : voir EstJouable)
    public int longueurPlatMax = 6;
    public int nbPlateformesMax = 8;     // plateformes flottantes par niveau
    public int ecartPlateforme = 1;      // cases vides entre le sol et une plateforme
}

// Réglages de la note : pour chaque critère, une valeur idéale (cible),
// une pénalité par unité d'écart, et un poids.
[Serializable]
public class CriteresNote
{
    public double cibleTrous = 10;               // nombre de trous idéal (pour 100 colonnes)
    public double penaliteTrous = 1.5;           // points perdus (sur 10) par trou d'écart
    public double poidsTrous = 1;

    public double cibleChangementsSol = 20;      // nombre idéal de montées/descentes
    public double penaliteChangementsSol = 0.75;
    public double poidsChangementsSol = 1;

    public double cibleHauteurMoyenne = 2.0;     // hauteur moyenne idéale du sol (en cases)
    public double penaliteHauteurMoyenne = 10;   // points perdus par case d'écart (1 par 0,1)
    public double poidsHauteurMoyenne = 1;

    public double ciblePlateformesUtiles = 5;    // plateformes placées au-dessus d'un trou
    public double penalitePlateformesUtiles = 2;
    public double poidsPlateformesUtiles = 1;

    public double cibleVarieteHauteurs = 3;      // nombre de hauteurs de sol différentes utilisées
    public double penaliteVarieteHauteurs = 5;
    public double poidsVarieteHauteurs = 1;
}

// Réglages de l'algorithme génétique.
[Serializable]
public class ParametresGenetique
{
    public int taillePopulation = 5;      // nombre de niveaux à chaque génération
    public int nbElites = 1;              // meilleurs niveaux recopiés tels quels
    public double probaMutation = 0.4;    // chance de muter un enfant
    public double seuil = 95;             // note à atteindre (sur 100)
    public int generationsMax = 30000;    // on s'arrête là si le seuil n'est pas atteint
}

public static class NiveauLogique
{
    // Noms des tuiles : ce sont les noms des fichiers de Free/Terrain/meta_heuristic
    public const string HERBE_PLAT = "top_flat_grass";
    public const string HERBE_COIN_GAUCHE = "top_left_corner_grass";
    public const string HERBE_COIN_DROIT = "top_right_corner_grass";
    public const string HERBE_MONTEE = "up_grass";      // la colonne de droite est plus haute
    public const string HERBE_DESCENTE = "down_grass";  // la colonne de gauche est plus haute
    public const string TERRE = "inside_grass";
    public const string TERRE_BORD_GAUCHE = "left_side_grass";
    public const string TERRE_BORD_DROIT = "right_side_grass";
    public const string PLATEFORME = "flat_floating_platform";
    public const string PLATEFORME_GAUCHE = "left_side_floating_platform";
    public const string PLATEFORME_DROITE = "right_side_floating_platform";

    public const int MARCHE_MAX = 2; // on monte ou descend d'au plus 2 cases d'un coup

    static int SolMax(ParametresGeneration p) { return Math.Max(1, p.hauteur - 2); }

    // =======================================================================
    // 1. GÉNÉRATION (méthode constructive)
    // On avance de gauche à droite en posant des morceaux : du plat, une
    // marche (+1, -1, +2 ou -2) ou un trou. Le niveau obtenu est jouable.
    // =======================================================================
    public static Niveau Generer(ParametresGeneration p, Random rng)
    {
        int solMax = SolMax(p);
        int[] h = new int[p.longueur];

        int courant = Math.Min(2, solMax);
        int x = 0;

        // Zone de départ
        for (; x < p.zoneSureDebutFin && x < p.longueur; x++) h[x] = courant;

        int finZoneCentrale = p.longueur - p.zoneSureDebutFin;
        bool dernierEtaitTrou = false;

        while (x < finZoneCentrale)
        {
            double tirage = rng.NextDouble();

            if (!dernierEtaitTrou && tirage < p.probaTrou && finZoneCentrale - x >= 1 + p.longueurPlatMin)
            {
                // TROU : on laisse des colonnes à 0
                int largeur = rng.Next(1, p.largeurTrouMax + 1);
                largeur = Math.Min(largeur, finZoneCentrale - x - p.longueurPlatMin);
                for (int i = 0; i < largeur; i++) h[x++] = 0;
                dernierEtaitTrou = true;

                // Après un trou, le sol reprend au même niveau, un cran plus haut ou plus bas
                courant = Borner(courant + rng.Next(-1, 2), 1, solMax);
                continue;
            }

            // Pas de marche juste après un trou : le sol a déjà pu changer d'un cran
            if (!dernierEtaitTrou && tirage < p.probaTrou + p.probaMarche)
            {
                int taille = rng.NextDouble() < p.probaMarcheDouble ? 2 : 1;
                int sens = rng.Next(0, 2) == 0 ? -1 : 1;
                int cible = courant + sens * taille;
                if (cible < 1 || cible > solMax) cible = courant - sens * taille;
                if (cible < 1 || cible > solMax) cible = Borner(courant + sens, 1, solMax);
                courant = cible;
            }

            // PLAT : quelques colonnes à la même hauteur (au moins 2)
            int longueurPlat = rng.Next(p.longueurPlatMin, p.longueurPlatMax + 1);
            if (finZoneCentrale - x - longueurPlat < p.longueurPlatMin) longueurPlat = finZoneCentrale - x;
            for (int i = 0; i < longueurPlat && x < finZoneCentrale; i++) h[x++] = courant;
            dernierEtaitTrou = false;
        }

        // Zone d'arrivée
        for (; x < p.longueur; x++) h[x] = courant;

        Niveau niveau = new Niveau();
        niveau.hauteurs = h;
        AjouterPlateformes(niveau, p, rng);
        return niveau;
    }

    // Hauteur "visible" d'une colonne : une colonne qui touche une marche
    // porte aussi le mur de la marche (up_grass + bord + coin), donc elle
    // monte jusqu'à la hauteur de sa voisine.
    public static int HauteurVisible(Niveau n, int x)
    {
        int h = n.hauteurs[x];
        if (h == 0) return 0;
        int hG = x > 0 ? n.hauteurs[x - 1] : h;
        int hD = x < n.Longueur - 1 ? n.hauteurs[x + 1] : h;
        if (hD > h) return hD;
        if (hG > h) return hG;
        return h;
    }

    // Pose des plateformes flottantes, "ecartPlateforme" cases au-dessus du sol,
    // sans chevauchement et sans sortir de la grille.
    static void AjouterPlateformes(Niveau niveau, ParametresGeneration p, Random rng)
    {
        int essais = 0;
        while (niveau.plateformes.Count < p.nbPlateformesMax && essais < 100)
        {
            essais++;
            int longueur = rng.Next(2, 5);
            int min = p.zoneSureDebutFin;
            int max = niveau.Longueur - p.zoneSureDebutFin - longueur;
            if (max <= min) return;
            int debut = rng.Next(min, max);
            Plateforme pf = PlateformeA(niveau, p, debut, longueur);
            if (pf != null) niveau.plateformes.Add(pf);
        }
    }

    // Crée une plateforme à cet endroit si c'est possible, sinon renvoie null
    static Plateforme PlateformeA(Niveau niveau, ParametresGeneration p, int debut, int longueur)
    {
        int solLePlusHaut = 1;
        for (int i = debut - 1; i <= debut + longueur; i++)
        {
            if (i < 0 || i >= niveau.Longueur) continue;
            solLePlusHaut = Math.Max(solLePlusHaut, HauteurVisible(niveau, i));
        }
        int ligne = solLePlusHaut + p.ecartPlateforme;
        if (ligne > p.hauteur - 1) return null;

        // Pas de chevauchement avec une autre plateforme (et au moins 1 case d'écart)
        foreach (Plateforme autre in niveau.plateformes)
        {
            if (debut <= autre.debut + autre.longueur && autre.debut <= debut + longueur) return null;
        }

        Plateforme pf = new Plateforme();
        pf.debut = debut;
        pf.longueur = longueur;
        pf.ligne = ligne;
        return pf;
    }

    static int Borner(int v, int min, int max)
    {
        return Math.Max(min, Math.Min(max, v));
    }

    // =======================================================================
    // 2. VÉRIFICATION : le niveau est-il jouable ?
    // Utilisée après chaque croisement et chaque mutation.
    // =======================================================================
    public static bool EstJouable(Niveau n, ParametresGeneration p)
    {
        int solMax = SolMax(p);
        int L = n.Longueur;

        // Départ et arrivée plats et sans trou
        for (int i = 0; i < p.zoneSureDebutFin; i++)
        {
            if (n.hauteurs[i] == 0 || n.hauteurs[i] != n.hauteurs[0]) return false;
            if (n.hauteurs[L - 1 - i] == 0 || n.hauteurs[L - 1 - i] != n.hauteurs[L - 1]) return false;
        }

        int x = 0;
        int solAvant = -1;
        while (x < L)
        {
            int h = n.hauteurs[x];
            int debut = x;
            while (x < L && n.hauteurs[x] == h) x++;
            int longueur = x - debut;

            if (h == 0)
            {
                if (longueur > p.largeurTrouMax) return false;   // trou trop large
                if (x < L && solAvant > 0 && n.hauteurs[x] - solAvant > 1) return false; // trop haut après le saut
            }
            else
            {
                if (h < 1 || h > solMax) return false;
                if (longueur < 2) return false;                 // pas de colonne isolée

                // Une colonne collée à une marche plus haute porte le mur de la marche.
                // Il doit rester au moins une colonne de vrai sol entre les deux murs,
                // sinon le creux est entièrement caché par les murs.
                int murs = 0;
                if (debut > 0 && n.hauteurs[debut - 1] > h) murs++;
                if (x < L && n.hauteurs[x] > h) murs++;
                if (longueur - murs < 1) return false;
                if (debut > 0 && n.hauteurs[debut - 1] > 0 && Math.Abs(h - n.hauteurs[debut - 1]) > MARCHE_MAX) return false;
                solAvant = h;
            }
        }

        // Plateformes : dans la grille, au-dessus du sol visible, sans chevauchement
        for (int k = 0; k < n.plateformes.Count; k++)
        {
            Plateforme pf = n.plateformes[k];
            if (pf.debut < 0 || pf.debut + pf.longueur > L || pf.ligne > p.hauteur - 1) return false;
            for (int i = pf.debut; i < pf.debut + pf.longueur; i++)
                if (HauteurVisible(n, i) > pf.ligne - p.ecartPlateforme) return false;
            for (int j = k + 1; j < n.plateformes.Count; j++)
            {
                Plateforme autre = n.plateformes[j];
                if (pf.debut <= autre.debut + autre.longueur && autre.debut <= pf.debut + pf.longueur) return false;
            }
        }
        return true;
    }

    // =======================================================================
    // 3. TRADUCTION EN TUILES
    // Renvoie un tableau [colonne, ligne] de noms de tuiles (null = vide).
    // La ligne 0 est en bas.
    // Pour une marche, la colonne la plus basse reçoit up_grass (ou down_grass),
    // puis le bord du mur, puis le coin d'herbe tout en haut.
    // =======================================================================
    public static string[,] VersTuiles(Niveau niveau, int hauteurGrille)
    {
        int L = niveau.Longueur;
        string[,] grille = new string[L, hauteurGrille];

        for (int x = 0; x < L; x++)
        {
            int h = niveau.hauteurs[x];
            if (h == 0) continue; // trou

            // Hors du niveau, on fait comme si le sol continuait à la même hauteur
            int hG = x > 0 ? niveau.hauteurs[x - 1] : h;
            int hD = x < L - 1 ? niveau.hauteurs[x + 1] : h;

            // Hauteur VISIBLE des voisines : si la voisine est la colonne basse
            // d'une marche, elle porte déjà le mur de la marche. Notre colonne ne
            // doit donc pas dessiner son propre bord de ce côté, sinon on aurait
            // deux bords collés et un trou de ciel entre les deux.
            int vG = x > 0 ? HauteurVisible(niveau, x - 1) : h;
            int vD = x < L - 1 ? HauteurVisible(niveau, x + 1) : h;

            // Sol de la colonne
            for (int y = 0; y < h && y < hauteurGrille; y++)
            {
                if (y == h - 1)
                {
                    if (hD > h) grille[x, y] = HERBE_MONTEE;
                    else if (hG > h) grille[x, y] = HERBE_DESCENTE;
                    else if (hG == 0 && hD == 0) grille[x, y] = HERBE_PLAT;
                    else if (hG == 0) grille[x, y] = HERBE_COIN_GAUCHE;
                    else if (hD == 0) grille[x, y] = HERBE_COIN_DROIT;
                    else grille[x, y] = HERBE_PLAT;
                }
                else
                {
                    // Terre sous l'herbe : on montre un bord si le voisin est vide à cette hauteur
                    bool bordGauche = vG <= y;
                    bool bordDroit = vD <= y;
                    if (bordGauche && !bordDroit) grille[x, y] = TERRE_BORD_GAUCHE;
                    else if (bordDroit && !bordGauche) grille[x, y] = TERRE_BORD_DROIT;
                    else grille[x, y] = TERRE;
                }
            }

            // Mur de la marche, au-dessus de up_grass / down_grass
            if (hD > h)
            {
                for (int y = h; y < hD - 1 && y < hauteurGrille; y++) grille[x, y] = TERRE_BORD_GAUCHE;
                if (hD - 1 < hauteurGrille) grille[x, hD - 1] = HERBE_COIN_GAUCHE;
            }
            else if (hG > h)
            {
                for (int y = h; y < hG - 1 && y < hauteurGrille; y++) grille[x, y] = TERRE_BORD_DROIT;
                if (hG - 1 < hauteurGrille) grille[x, hG - 1] = HERBE_COIN_DROIT;
            }
        }

        foreach (Plateforme pf in niveau.plateformes)
        {
            for (int i = 0; i < pf.longueur; i++)
            {
                int x = pf.debut + i;
                if (x < 0 || x >= L || pf.ligne >= hauteurGrille) continue;
                string tuile = PLATEFORME;
                if (pf.longueur > 1 && i == 0) tuile = PLATEFORME_GAUCHE;
                else if (pf.longueur > 1 && i == pf.longueur - 1) tuile = PLATEFORME_DROITE;
                grille[x, pf.ligne] = tuile;
            }
        }
        return grille;
    }

    // =======================================================================
    // 4. MESURES utilisées par la note
    // =======================================================================

    // Nombre de trous (un trou de 3 colonnes compte pour 1)
    public static int CompterTrous(Niveau n)
    {
        int trous = 0;
        for (int x = 0; x < n.Longueur; x++)
            if (n.hauteurs[x] == 0 && (x == 0 || n.hauteurs[x - 1] != 0)) trous++;
        return trous;
    }

    // Nombre de changements de hauteur du sol (montées + descentes),
    // en comparant chaque colonne de sol à la précédente (les trous sont sautés)
    public static int CompterChangementsSol(Niveau n)
    {
        int changements = 0;
        int precedent = -1;
        for (int x = 0; x < n.Longueur; x++)
        {
            int h = n.hauteurs[x];
            if (h == 0) continue;
            if (precedent != -1 && h != precedent) changements++;
            precedent = h;
        }
        return changements;
    }

    // Hauteur moyenne du sol, sans compter les trous
    public static double HauteurMoyenne(Niveau n)
    {
        int somme = 0, nb = 0;
        foreach (int h in n.hauteurs)
        {
            if (h == 0) continue;
            somme += h;
            nb++;
        }
        return nb == 0 ? 0 : (double)somme / nb;
    }

    // Plateformes utiles : au moins une de leurs cases est au-dessus d'un trou
    public static int CompterPlateformesUtiles(Niveau n)
    {
        int utiles = 0;
        foreach (Plateforme pf in n.plateformes)
        {
            for (int i = pf.debut; i < pf.debut + pf.longueur; i++)
            {
                if (i >= 0 && i < n.Longueur && n.hauteurs[i] == 0) { utiles++; break; }
            }
        }
        return utiles;
    }

    // Variété des hauteurs : combien de hauteurs de sol différentes sont utilisées
    public static int CompterHauteursDifferentes(Niveau n)
    {
        HashSet<int> vues = new HashSet<int>();
        foreach (int h in n.hauteurs) if (h > 0) vues.Add(h);
        return vues.Count;
    }

    // =======================================================================
    // 5. NOTE (fitness) sur 100
    // Chaque critère donne entre 0 et 10 points : 10 si la valeur est égale
    // à la cible, puis on retire "pénalité" points par unité d'écart.
    // La note finale est la moyenne pondérée, ramenée sur 100.
    // =======================================================================
    public static double Noter(Niveau n, CriteresNote c)
    {
        int trous = CompterTrous(n);
        int changements = CompterChangementsSol(n);
        double moyenne = HauteurMoyenne(n);
        int utiles = CompterPlateformesUtiles(n);
        int variete = CompterHauteursDifferentes(n);

        double sTrous = PointsCritere(trous, c.cibleTrous, c.penaliteTrous);
        double sChang = PointsCritere(changements, c.cibleChangementsSol, c.penaliteChangementsSol);
        double sMoy = PointsCritere(moyenne, c.cibleHauteurMoyenne, c.penaliteHauteurMoyenne);
        double sUtiles = PointsCritere(utiles, c.ciblePlateformesUtiles, c.penalitePlateformesUtiles);
        double sVariete = PointsCritere(variete, c.cibleVarieteHauteurs, c.penaliteVarieteHauteurs);

        double totalPoids = c.poidsTrous + c.poidsChangementsSol + c.poidsHauteurMoyenne
                          + c.poidsPlateformesUtiles + c.poidsVarieteHauteurs;
        if (totalPoids <= 0) totalPoids = 1;
        double note = (sTrous * c.poidsTrous + sChang * c.poidsChangementsSol + sMoy * c.poidsHauteurMoyenne
                     + sUtiles * c.poidsPlateformesUtiles + sVariete * c.poidsVarieteHauteurs)
                     / totalPoids * 10.0;

        n.note = note;
        n.detailNote = string.Format(
            "trous = {0} ({1:0.0}/10) | changements de sol = {2} ({3:0.0}/10) | hauteur moyenne = {4:0.00} ({5:0.0}/10) | plateformes utiles = {6} ({7:0.0}/10) | hauteurs différentes = {8} ({9:0.0}/10)",
            trous, sTrous, changements, sChang, moyenne, sMoy, utiles, sUtiles, variete, sVariete);
        return note;
    }

    static double PointsCritere(double valeur, double cible, double penalite)
    {
        return Math.Max(0, 10 - Math.Abs(valeur - cible) * penalite);
    }

    // =======================================================================
    // 6. ALGORITHME GÉNÉTIQUE
    // =======================================================================

    // CROISEMENT : le début du parent A + la fin du parent B.
    // On coupe à une colonne où les deux parents ont la même hauteur de sol,
    // pour que le raccord soit propre. Les plateformes suivent leur morceau.
    // Renvoie null si aucun enfant jouable n'a été trouvé.
    public static Niveau Croiser(Niveau a, Niveau b, ParametresGeneration p, Random rng)
    {
        List<int> coupes = new List<int>();
        for (int x = p.zoneSureDebutFin; x < a.Longueur - p.zoneSureDebutFin; x++)
            if (a.hauteurs[x] > 0 && a.hauteurs[x] == b.hauteurs[x]) coupes.Add(x);

        for (int essai = 0; essai < 10 && coupes.Count > 0; essai++)
        {
            int coupe = coupes[rng.Next(coupes.Count)];
            Niveau enfant = new Niveau();
            enfant.hauteurs = new int[a.Longueur];
            for (int x = 0; x < a.Longueur; x++) enfant.hauteurs[x] = x <= coupe ? a.hauteurs[x] : b.hauteurs[x];

            foreach (Plateforme pf in a.plateformes)
                if (pf.debut + pf.longueur - 1 < coupe) enfant.plateformes.Add(pf.Copie());
            foreach (Plateforme pf in b.plateformes)
                if (pf.debut > coupe + 1) enfant.plateformes.Add(pf.Copie());

            enfant.origine = "croisement";
            if (EstJouable(enfant, p)) return enfant;
        }
        return null;
    }

    // MUTATION : on remplace un morceau du niveau par un morceau d'un niveau
    // tout neuf (au hasard), puis on ajoute ou enlève parfois une plateforme.
    public static Niveau Muter(Niveau n, ParametresGeneration p, Random rng)
    {
        for (int essai = 0; essai < 10; essai++)
        {
            Niveau neuf = Generer(p, rng);
            List<int> raccords = new List<int>();
            for (int x = p.zoneSureDebutFin; x < n.Longueur - p.zoneSureDebutFin; x++)
                if (n.hauteurs[x] > 0 && n.hauteurs[x] == neuf.hauteurs[x]) raccords.Add(x);
            if (raccords.Count < 2) continue;

            int i1 = raccords[rng.Next(raccords.Count)];
            int i2 = raccords[rng.Next(raccords.Count)];
            int debut = Math.Min(i1, i2), fin = Math.Max(i1, i2);
            if (fin - debut > 25) fin = debut + 25; // petit morceau seulement
            while (fin > debut && !(n.hauteurs[fin] > 0 && n.hauteurs[fin] == neuf.hauteurs[fin])) fin--;
            if (fin == debut) continue;

            Niveau mutant = new Niveau();
            mutant.hauteurs = (int[])n.hauteurs.Clone();
            for (int x = debut + 1; x < fin; x++) mutant.hauteurs[x] = neuf.hauteurs[x];

            foreach (Plateforme pf in n.plateformes)
                if (pf.debut + pf.longueur - 1 <= debut || pf.debut >= fin) mutant.plateformes.Add(pf.Copie());
            foreach (Plateforme pf in neuf.plateformes)
                if (pf.debut > debut + 1 && pf.debut + pf.longueur - 1 < fin - 1) mutant.plateformes.Add(pf.Copie());

            // Parfois, on essaie d'ajouter une plateforme au-dessus d'un trou
            if (rng.NextDouble() < 0.5) EssayerPlateformeSurTrou(mutant, p, rng);
            // Parfois, on enlève une plateforme
            else if (mutant.plateformes.Count > 0 && rng.NextDouble() < 0.3)
                mutant.plateformes.RemoveAt(rng.Next(mutant.plateformes.Count));

            mutant.origine = "mutation";
            if (EstJouable(mutant, p)) return mutant;
        }
        return null;
    }

    static void EssayerPlateformeSurTrou(Niveau n, ParametresGeneration p, Random rng)
    {
        List<int> trous = new List<int>();
        for (int x = 0; x < n.Longueur; x++) if (n.hauteurs[x] == 0) trous.Add(x);
        if (trous.Count == 0) return;
        int t = trous[rng.Next(trous.Count)];
        int longueur = rng.Next(2, 4);
        int debut = t - rng.Next(0, longueur);
        if (debut < p.zoneSureDebutFin || debut + longueur > n.Longueur - p.zoneSureDebutFin) return;
        Plateforme pf = PlateformeA(n, p, debut, longueur);
        if (pf != null) n.plateformes.Add(pf);
    }

    // Choisit un parent : on tire 2 niveaux au hasard et on garde le meilleur (tournoi)
    static Niveau Tournoi(List<Niveau> pop, Random rng)
    {
        Niveau a = pop[rng.Next(pop.Count)];
        Niveau b = pop[rng.Next(pop.Count)];
        return a.note >= b.note ? a : b;
    }

    // Boucle complète de l'algorithme génétique.
    // "initiale" : la population de départ (déjà notée).
    // Renvoie la population finale, triée de la meilleure à la moins bonne.
    // "historique" reçoit une ligne à chaque fois que le meilleur s'améliore.
    public static List<Niveau> Evoluer(List<Niveau> initiale, ParametresGeneration p, CriteresNote c,
                                       ParametresGenetique g, Random rng, List<string> historique,
                                       out int generations)
    {
        List<Niveau> pop = new List<Niveau>(initiale);
        Trier(pop);
        double meilleureNote = pop[0].note;
        historique.Add(string.Format("Génération 0 : meilleure note {0:0.0}/100", meilleureNote));

        generations = 0;
        while (pop[0].note < g.seuil && generations < g.generationsMax)
        {
            generations++;
            List<Niveau> suivante = new List<Niveau>();

            // Élitisme : les meilleurs passent directement
            for (int i = 0; i < g.nbElites && i < pop.Count; i++) suivante.Add(pop[i]);

            // Enfants : croisement de 2 parents, puis mutation éventuelle
            int securite = 0;
            while (suivante.Count < g.taillePopulation && securite++ < 200)
            {
                Niveau enfant = Croiser(Tournoi(pop, rng), Tournoi(pop, rng), p, rng);
                if (enfant == null || rng.NextDouble() < g.probaMutation)
                {
                    Niveau mutant = Muter(enfant ?? Tournoi(pop, rng), p, rng);
                    if (mutant != null) enfant = mutant;
                }
                if (enfant == null) continue;
                Noter(enfant, c);
                suivante.Add(enfant);
            }

            pop = suivante;
            Trier(pop);
            if (pop[0].note > meilleureNote)
            {
                meilleureNote = pop[0].note;
                historique.Add(string.Format("Génération {0} : meilleure note {1:0.0}/100 ({2})",
                                             generations, meilleureNote, pop[0].origine));
            }
        }
        return pop;
    }

    static void Trier(List<Niveau> pop)
    {
        pop.Sort((x, y) => y.note.CompareTo(x.note));
    }

    // Petit dessin texte du niveau, pratique pour la console
    public static string VersTexte(Niveau niveau, int hauteurGrille)
    {
        string[,] g = VersTuiles(niveau, hauteurGrille);
        StringBuilder sb = new StringBuilder();
        for (int y = hauteurGrille - 1; y >= 0; y--)
        {
            for (int x = 0; x < niveau.Longueur; x++)
            {
                string t = g[x, y];
                if (t == null) sb.Append('.');
                else if (t.Contains("floating")) sb.Append('=');
                else if (t == TERRE || t == TERRE_BORD_GAUCHE || t == TERRE_BORD_DROIT) sb.Append('#');
                else sb.Append('^');
            }
            sb.Append('\n');
        }
        return sb.ToString();
    }
}

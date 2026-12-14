using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

// ---------------------------------------------------------------------------
// À poser sur l'objet Grid de la scène.
// Au lancement (ou clic droit sur le composant > "Générer les niveaux") :
//   1. génère une population de départ (5 niveaux par défaut) et les note ;
//   2. fait évoluer cette population avec un algorithme génétique
//      (croisement de deux niveaux + mutation) jusqu'à atteindre le seuil
//      (95/100 par défaut) ;
//   3. dessine chaque niveau de la population finale dans sa propre Tilemap,
//      enfant de la Grid : le meilleur en bas (y = 0), les autres au-dessus ;
//   4. affiche dans la console les notes de départ, la progression et le résultat.
// Les tuiles sont lues directement dans la palette meta_heur_palette.
// ---------------------------------------------------------------------------
[RequireComponent(typeof(Grid))]
public class GenerateurNiveaux : MonoBehaviour
{
    [Header("Palette")]
    [Tooltip("Glisser ici Assets/Palettes/meta_heur_palette")]
    public GameObject palette;
    [Tooltip("Donne à la Grid la même taille de case que la palette")]
    public bool copierTailleCaseDeLaPalette = true;

    [Header("Génération")]
    [Tooltip("0 = différent à chaque lancement ; autre valeur = toujours les mêmes niveaux")]
    public int graine = 0;
    public ParametresGeneration parametres = new ParametresGeneration();

    [Header("Note")]
    public CriteresNote criteres = new CriteresNote();

    [Header("Algorithme génétique")]
    [Tooltip("Si décoché : on génère seulement la population de départ et on garde la meilleure")]
    public bool utiliserGenetique = true;
    public ParametresGenetique genetique = new ParametresGenetique();

    [Header("Affichage")]
    [Tooltip("Si décoché, seul le meilleur niveau est dessiné")]
    public bool afficherTousLesNiveaux = true;
    [Tooltip("Lignes vides entre deux niveaux empilés")]
    public int espaceEntreNiveaux = 2;
    [Tooltip("Ajoute un TilemapCollider2D au meilleur niveau pour que le joueur puisse marcher dessus")]
    public bool collisionsSurLeMeilleur = true;

    // Tuiles de la palette, rangées par nom (ex. "top_flat_grass")
    Dictionary<string, TileBase> tuiles;

    void Start()
    {
        GenererLesNiveaux();
    }

    [ContextMenu("Générer les niveaux")]
    public void GenererLesNiveaux()
    {
        if (!ChargerPalette()) return;
        SupprimerAnciensNiveaux();

        System.Random rng = graine == 0 ? new System.Random() : new System.Random(graine);

        // 1 : population de départ
        List<Niveau> depart = new List<Niveau>();
        for (int i = 0; i < genetique.taillePopulation; i++)
        {
            Niveau n = NiveauLogique.Generer(parametres, rng);
            NiveauLogique.Noter(n, criteres);
            depart.Add(n);
        }
        string resumeDepart = "Population de départ :";
        for (int i = 0; i < depart.Count; i++)
            resumeDepart += string.Format("\n  Niveau {0} : {1:0.0}/100  ({2})", i + 1, depart[i].note, depart[i].detailNote);
        Debug.Log(resumeDepart);

        // 2 : algorithme génétique
        List<Niveau> finale;
        if (utiliserGenetique)
        {
            List<string> historique = new List<string>();
            int generations;
            finale = NiveauLogique.Evoluer(depart, parametres, criteres, genetique, rng, historique, out generations);

            string bilan = finale[0].note >= genetique.seuil
                ? string.Format("Seuil de {0}/100 atteint en {1} générations.", genetique.seuil, generations)
                : string.Format("Seuil de {0}/100 NON atteint après {1} générations (meilleure note : {2:0.0}).",
                                genetique.seuil, generations, finale[0].note);
            Debug.Log(bilan + "\nProgression du meilleur niveau :\n  " + string.Join("\n  ", historique.ToArray()));
        }
        else
        {
            finale = new List<Niveau>(depart);
            finale.Sort((a, b) => b.note.CompareTo(a.note));
        }

        // 3 : dessiner (le meilleur en bas, les autres au-dessus)
        for (int i = 0; i < finale.Count; i++)
        {
            bool estLeMeilleur = i == 0;
            if (!estLeMeilleur && !afficherTousLesNiveaux) break;

            int decalageY = i * (parametres.hauteur + espaceEntreNiveaux);
            string nom = string.Format("Niveau {0} - note {1:0.0}/100{2}", i + 1, finale[i].note,
                                       estLeMeilleur ? " (MEILLEUR)" : "");
            Dessiner(finale[i], nom, decalageY, estLeMeilleur && collisionsSurLeMeilleur);
        }

        // 4 : le meilleur niveau dans la console
        Debug.Log(string.Format("MEILLEUR NIVEAU : {0:0.0}/100\n{1}\n{2}", finale[0].note, finale[0].detailNote,
                                NiveauLogique.VersTexte(finale[0], parametres.hauteur)));
    }

    // Lit toutes les tuiles de la palette et les range par nom
    bool ChargerPalette()
    {
        if (palette == null)
        {
            Debug.LogError("GenerateurNiveaux : glisser la palette meta_heur_palette dans le champ \"Palette\".");
            return false;
        }

        tuiles = new Dictionary<string, TileBase>();
        foreach (Tilemap tm in palette.GetComponentsInChildren<Tilemap>(true))
        {
            foreach (Vector3Int pos in tm.cellBounds.allPositionsWithin)
            {
                TileBase t = tm.GetTile(pos);
                if (t != null && !tuiles.ContainsKey(t.name)) tuiles[t.name] = t;
            }
        }

        if (copierTailleCaseDeLaPalette)
        {
            Grid grillePalette = palette.GetComponent<Grid>();
            if (grillePalette != null) GetComponent<Grid>().cellSize = grillePalette.cellSize;
        }

        // Vérifier qu'il ne manque aucune tuile utilisée par le générateur
        string[] necessaires =
        {
            NiveauLogique.HERBE_PLAT, NiveauLogique.HERBE_COIN_GAUCHE, NiveauLogique.HERBE_COIN_DROIT,
            NiveauLogique.HERBE_MONTEE, NiveauLogique.HERBE_DESCENTE, NiveauLogique.TERRE,
            NiveauLogique.TERRE_BORD_GAUCHE, NiveauLogique.TERRE_BORD_DROIT, NiveauLogique.PLATEFORME,
            NiveauLogique.PLATEFORME_GAUCHE, NiveauLogique.PLATEFORME_DROITE
        };
        foreach (string nom in necessaires)
        {
            if (!tuiles.ContainsKey(nom))
                Debug.LogWarning("GenerateurNiveaux : la tuile \"" + nom + "\" n'est pas dans la palette, elle restera vide.");
        }
        return true;
    }

    // Supprime les niveaux créés par un lancement précédent
    void SupprimerAnciensNiveaux()
    {
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            Transform enfant = transform.GetChild(i);
            if (!enfant.name.StartsWith("Niveau ")) continue;
            if (Application.isPlaying) Destroy(enfant.gameObject);
            else DestroyImmediate(enfant.gameObject);
        }
    }

    // Crée une Tilemap enfant de la Grid et y pose les tuiles du niveau
    void Dessiner(Niveau niveau, string nom, int decalageY, bool avecCollisions)
    {
        GameObject go = new GameObject(nom);
        go.transform.SetParent(transform, false);
        Tilemap tilemap = go.AddComponent<Tilemap>();
        go.AddComponent<TilemapRenderer>();
        if (avecCollisions) go.AddComponent<TilemapCollider2D>();

        string[,] grille = NiveauLogique.VersTuiles(niveau, parametres.hauteur);
        for (int x = 0; x < niveau.Longueur; x++)
        {
            for (int y = 0; y < parametres.hauteur; y++)
            {
                string nomTuile = grille[x, y];
                TileBase tuile;
                if (nomTuile != null && tuiles.TryGetValue(nomTuile, out tuile))
                    tilemap.SetTile(new Vector3Int(x, y + decalageY, 0), tuile);
            }
        }
    }
}

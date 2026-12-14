using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class meta_heur_search : MonoBehaviour
{
    // grille de 4 lignes par X colonnes
    // on genere XX niveaux
    // on les evalue avec la fct fitness()
    // on garde les XX meilleurs et on regenere le reste (mutation/croisements)
    // quand un niveau atteint un seuil de notre fct fitness, on le garde definitivement.

    public int nb_of_col = 20;
    public int nb_of_individuals_per_gen = 5;

    // Start is called before the first frame update
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}

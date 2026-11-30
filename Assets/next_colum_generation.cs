using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class next_colum_generation : MonoBehaviour
{
    public Sprite[] colonnes;

    private int[][] succession = [  [1,2,3,6],          //0
                                    [1,2,3,6],
                                    [0,11,13,15,16],    //2
                                    [4,9],  
                                    [4,5,9,12],         //4
                                    [1,2],
                                    [7,10],        //6
                                    [7,8,10,14],
                                    [1,2],          //8
                                    [7,10],
                                    [4,5,9,12],         //10
                                    [4,5,9,12],
                                    [0,11,13,15,16],    //12
                                    [7,8,10,14],
                                    [0,11,13,15,16],    //14
                                    [16],
                                    [0,11,13,15,16]];   //16
    
    private int[][] condition_n_moins_1 = [ [0:16],//0
                                            [0:16],
                                            [0:16],//2
                                            [0:16],
                                            [0:16],//4
                                            [0:16],
                                            [5,8],//6
                                            [0:16],
                                            [0:16],//8
                                            [0:16],
                                            [0:16],//10
                                            [0:15],
                                            [0:16],//12
                                            [12,14],
                                            [0:16],//14
                                            [0:16],
                                            [0:15]];//16
    // Start is called before the first frame update
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}

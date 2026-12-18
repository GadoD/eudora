using System.Collections.Generic;

namespace SagaRPG
{
    public enum Slot { Arma, Armadura, Cabeca }

    public class ItemSaga
    {
        public readonly string id, nome, dono, conjunto;
        public readonly Slot slot;
        public readonly string[] ossos;
        public readonly int ataque, defesa, mana;

        public ItemSaga(string id, string nome, string dono, Slot slot, string conjunto, int ataque, int defesa, int mana, string ossos)
        {
            this.id = id; this.nome = nome; this.dono = dono; this.slot = slot;
            this.conjunto = conjunto; this.ataque = ataque; this.defesa = defesa; this.mana = mana; this.ossos = ossos.Split(',');
        }
    }

    public static class CatalogoItens
    {
        public static readonly List<ItemSaga> Todos = new List<ItemSaga>
        {
            new ItemSaga("Paulo_Arma_Padrao", "Violão", "Paulo", Slot.Arma, "Padrao", 10, 0, 0, "Tronco"),
            new ItemSaga("Paulo_Armadura_Padrao", "Cachecol vermelho", "Paulo", Slot.Armadura, "Padrao", 0, 5, 0, "Tronco"),
            new ItemSaga("Paulo_Arma_Viajante", "Alaúde de viagem", "Paulo", Slot.Arma, "Viajante", 8, 0, 2, "Tronco"),
            new ItemSaga("Paulo_Armadura_Viajante", "Capa de viajante", "Paulo", Slot.Armadura, "Viajante", 0, 8, 5, "Capa,Tronco,Quadril"),
            new ItemSaga("Paulo_Cabeca_Viajante", "Chapéu de viajante", "Paulo", Slot.Cabeca, "Viajante", 0, 3, 5, "Cabeca"),
            new ItemSaga("Paulo_Arma_Batalha", "Guitarra-machado", "Paulo", Slot.Arma, "Batalha", 15, 2, 0, "Tronco"),
            new ItemSaga("Paulo_Armadura_Batalha", "Peitoral de batalha", "Paulo", Slot.Armadura, "Batalha", 0, 16, 0, "Tronco,Braco_D,Braco_E"),
            new ItemSaga("Paulo_Cabeca_Batalha", "Elmo aberto", "Paulo", Slot.Cabeca, "Batalha", 0, 7, 0, "Cabeca"),
            new ItemSaga("Paulo_Armadura_Reliquia", "Manto relíquia", "Paulo", Slot.Armadura, "Reliquia", 0, 14, 20, "Capa,Tronco,Braco_D,Braco_E"),
            new ItemSaga("Paulo_Cabeca_Reliquia", "Coroa relíquia", "Paulo", Slot.Cabeca, "Reliquia", 2, 5, 12, "Cabeca"),
            new ItemSaga("Timoteo_Arma_Padrao", "Cajado de rubi", "Timoteo", Slot.Arma, "Padrao", 10, 0, 0, "Mao_D"),
            new ItemSaga("Timoteo_Armadura_Padrao", "Capa vinho", "Timoteo", Slot.Armadura, "Padrao", 0, 5, 0, "Capa"),
            new ItemSaga("Timoteo_Arma_Viajante", "Adaga ritual", "Timoteo", Slot.Arma, "Viajante", 8, 0, 2, "Mao_D"),
            new ItemSaga("Timoteo_Armadura_Viajante", "Capa de viajante", "Timoteo", Slot.Armadura, "Viajante", 0, 8, 5, "Capa,Tronco,Quadril"),
            new ItemSaga("Timoteo_Cabeca_Viajante", "Chapéu de viajante", "Timoteo", Slot.Cabeca, "Viajante", 0, 3, 5, "Cabeca"),
            new ItemSaga("Timoteo_Arma_Batalha", "Grimório", "Timoteo", Slot.Arma, "Batalha", 15, 2, 0, "Mao_D"),
            new ItemSaga("Timoteo_Armadura_Batalha", "Peitoral de batalha", "Timoteo", Slot.Armadura, "Batalha", 0, 16, 0, "Tronco,Braco_D,Braco_E"),
            new ItemSaga("Timoteo_Cabeca_Batalha", "Elmo aberto", "Timoteo", Slot.Cabeca, "Batalha", 0, 7, 0, "Cabeca"),
            new ItemSaga("Timoteo_Arma_Reliquia", "Cetro arcano", "Timoteo", Slot.Arma, "Reliquia", 18, 0, 15, "Mao_D"),
            new ItemSaga("Timoteo_Armadura_Reliquia", "Manto relíquia", "Timoteo", Slot.Armadura, "Reliquia", 0, 14, 20, "Capa,Tronco,Braco_D,Braco_E"),
            new ItemSaga("Timoteo_Cabeca_Reliquia", "Coroa relíquia", "Timoteo", Slot.Cabeca, "Reliquia", 2, 5, 12, "Cabeca"),
            new ItemSaga("Thiago_Arma_Padrao", "Espada", "Thiago", Slot.Arma, "Padrao", 10, 0, 0, "Mao_D"),
            new ItemSaga("Thiago_Armadura_Padrao", "Ombreira de aço", "Thiago", Slot.Armadura, "Padrao", 0, 5, 0, "Braco_E"),
            new ItemSaga("Thiago_Cabeca_Padrao", "Bandana vermelha", "Thiago", Slot.Cabeca, "Padrao", 0, 2, 3, "Cabeca"),
            new ItemSaga("Thiago_Arma_Viajante", "Machado de lenhador", "Thiago", Slot.Arma, "Viajante", 8, 0, 2, "Mao_D"),
            new ItemSaga("Thiago_Armadura_Viajante", "Capa de viajante", "Thiago", Slot.Armadura, "Viajante", 0, 8, 5, "Capa,Tronco,Quadril"),
            new ItemSaga("Thiago_Cabeca_Viajante", "Chapéu de viajante", "Thiago", Slot.Cabeca, "Viajante", 0, 3, 5, "Cabeca"),
            new ItemSaga("Thiago_Arma_Batalha", "Machado duplo", "Thiago", Slot.Arma, "Batalha", 15, 2, 0, "Mao_D"),
            new ItemSaga("Thiago_Armadura_Batalha", "Peitoral de batalha", "Thiago", Slot.Armadura, "Batalha", 0, 16, 0, "Tronco,Braco_D,Braco_E"),
            new ItemSaga("Thiago_Cabeca_Batalha", "Elmo aberto", "Thiago", Slot.Cabeca, "Batalha", 0, 7, 0, "Cabeca"),
            new ItemSaga("Thiago_Arma_Reliquia", "Montante negro", "Thiago", Slot.Arma, "Reliquia", 18, 0, 15, "Mao_D"),
            new ItemSaga("Thiago_Armadura_Reliquia", "Manto relíquia", "Thiago", Slot.Armadura, "Reliquia", 0, 14, 20, "Capa,Tronco,Braco_D,Braco_E"),
            new ItemSaga("Thiago_Cabeca_Reliquia", "Coroa relíquia", "Thiago", Slot.Cabeca, "Reliquia", 2, 5, 12, "Cabeca"),
            new ItemSaga("Francisco_Arma_Padrao", "Martelo e escudo", "Francisco", Slot.Arma, "Padrao", 10, 0, 0, "Mao_D,Mao_E"),
            new ItemSaga("Francisco_Armadura_Padrao", "Armadura de paladino", "Francisco", Slot.Armadura, "Padrao", 0, 5, 0, "Tronco,Braco_D,Braco_E,Capa"),
            new ItemSaga("Francisco_Arma_Viajante", "Espada e broquel", "Francisco", Slot.Arma, "Viajante", 8, 0, 2, "Mao_D,Mao_E"),
            new ItemSaga("Francisco_Armadura_Viajante", "Capa de viajante", "Francisco", Slot.Armadura, "Viajante", 0, 8, 5, "Capa,Tronco,Quadril"),
            new ItemSaga("Francisco_Cabeca_Viajante", "Chapéu de viajante", "Francisco", Slot.Cabeca, "Viajante", 0, 3, 5, "Cabeca"),
            new ItemSaga("Francisco_Arma_Batalha", "Lança e escudo torre", "Francisco", Slot.Arma, "Batalha", 15, 2, 0, "Mao_D,Mao_E"),
            new ItemSaga("Francisco_Armadura_Batalha", "Peitoral de batalha", "Francisco", Slot.Armadura, "Batalha", 0, 16, 0, "Tronco,Braco_D,Braco_E"),
            new ItemSaga("Francisco_Cabeca_Batalha", "Elmo aberto", "Francisco", Slot.Cabeca, "Batalha", 0, 7, 0, "Cabeca"),
            new ItemSaga("Francisco_Arma_Reliquia", "Maça sagrada e égide", "Francisco", Slot.Arma, "Reliquia", 18, 0, 15, "Mao_D,Mao_E"),
            new ItemSaga("Francisco_Armadura_Reliquia", "Manto relíquia", "Francisco", Slot.Armadura, "Reliquia", 0, 14, 20, "Capa,Tronco,Braco_D,Braco_E"),
            new ItemSaga("Francisco_Cabeca_Reliquia", "Coroa relíquia", "Francisco", Slot.Cabeca, "Reliquia", 2, 5, 12, "Cabeca"),
            new ItemSaga("Francisca_Armadura_Padrao", "Capa e capuz", "Francisca", Slot.Armadura, "Padrao", 0, 5, 0, "Capa,Tronco"),
            new ItemSaga("Francisca_Arma_Viajante", "Adaga de osso", "Francisca", Slot.Arma, "Viajante", 8, 0, 2, "Mao_D"),
            new ItemSaga("Francisca_Armadura_Viajante", "Capa de viajante", "Francisca", Slot.Armadura, "Viajante", 0, 8, 5, "Capa,Tronco,Quadril"),
            new ItemSaga("Francisca_Cabeca_Viajante", "Chapéu de viajante", "Francisca", Slot.Cabeca, "Viajante", 0, 3, 5, "Cabeca"),
            new ItemSaga("Francisca_Arma_Batalha", "Foice", "Francisca", Slot.Arma, "Batalha", 15, 2, 0, "Mao_D"),
            new ItemSaga("Francisca_Armadura_Batalha", "Peitoral de batalha", "Francisca", Slot.Armadura, "Batalha", 0, 16, 0, "Tronco,Braco_D,Braco_E"),
            new ItemSaga("Francisca_Cabeca_Batalha", "Elmo aberto", "Francisca", Slot.Cabeca, "Batalha", 0, 7, 0, "Cabeca"),
            new ItemSaga("Francisca_Arma_Reliquia", "Orbe das almas", "Francisca", Slot.Arma, "Reliquia", 18, 0, 15, "Mao_D"),
            new ItemSaga("Francisca_Armadura_Reliquia", "Manto relíquia", "Francisca", Slot.Armadura, "Reliquia", 0, 14, 20, "Capa,Tronco,Braco_D,Braco_E"),
            new ItemSaga("Francisca_Cabeca_Reliquia", "Coroa relíquia", "Francisca", Slot.Cabeca, "Reliquia", 2, 5, 12, "Cabeca"),
        };

        public static ItemSaga Buscar(string id)
        {
            return Todos.Find(i => i.id == id);
        }
    }
}

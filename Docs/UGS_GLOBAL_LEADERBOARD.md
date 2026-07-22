# Configuration UGS requise

Le code client est prêt, mais la ressource distante doit être créée dans le Dashboard Unity du projet lié.

1. Activez Authentication (connexion anonyme) et Leaderboards dans l'environnement de production.
2. Créez un leaderboard d'ID `global_best_score`, nommé **Meilleur score mondial**.
3. Choisissez l'ordre décroissant et la stratégie de mise à jour **conserver le meilleur score**.
4. Désactivez reset, tiers et buckets.

Les données publiques sont le nom de profil (16 caractères), l'identifiant d'avatar, le rang et le meilleur score. L'authentification anonyme persiste via le jeton géré par le SDK, mais peut devenir irrécupérable après désinstallation tant qu'aucun fournisseur récupérable n'est lié.
